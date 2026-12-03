"""
Dakos Code backend — FastAPI server that runs MiniCPM-3-4B (GGUF Q4_K_M).

Model: QuantFactory/MiniCPM3-4B-GGUF, file MiniCPM3-4B.Q4_K_M.gguf (~2.4 GB)
Engine: llama-cpp-python (CPU inference, no GPU required).
The model is TEXT ONLY — it cannot understand images, so this API
accepts text messages only and the app has no image upload.

Endpoints
----------
GET  /        -> service info
GET  /health  -> {"status": "ok"|"model_missing"|"error", "model_loaded": bool, ...}
GET  /models  -> model metadata
POST /chat    -> {"messages": [{"role": "user"|"assistant"|"system", "content": "..."}],
                  "max_tokens": 1024, "temperature": 0.7, "stream": false}
                returns {"reply": "...", "model": "MiniCPM3-4B", ...}
                with stream=true it returns Server-Sent Events:
                data: {"token": "..."} ... data: [DONE]

Environment variables
----------------------
DAKOS_CODE_MODEL       path to the GGUF file
                       (default: <backend_dir>/models/MiniCPM3-4B.Q4_K_M.gguf)
DAKOS_CODE_N_CTX       context window, default 8192 (model supports 32768)
DAKOS_CODE_N_THREADS   CPU threads, default = number of CPUs
DAKOS_CODE_N_GPU_LAYERS  GPU layers offloaded, default 0 (CPU only)
DAKOS_CODE_HOST / DAKOS_CODE_PORT  default 0.0.0.0:8000
(Old MINICLAUDE_* names still work as fallback.)

Run:
    python download_model.py        # downloads the GGUF file once (~2.4 GB)
    pip install -r requirements.txt
    python server.py                # or: uvicorn server:app --host 0.0.0.0 --port 8000
"""

from __future__ import annotations

import json
import os
import threading
from contextlib import asynccontextmanager
from pathlib import Path
from typing import Any, AsyncGenerator, Literal, Optional

from fastapi import FastAPI, HTTPException
from fastapi.middleware.cors import CORSMiddleware
from fastapi.responses import StreamingResponse
from pydantic import BaseModel, Field

BASE_DIR = Path(__file__).resolve().parent
DEFAULT_MODEL_PATH = BASE_DIR / "models" / "MiniCPM3-4B.Q4_K_M.gguf"

MODEL_REPO = "QuantFactory/MiniCPM3-4B-GGUF"
MODEL_FILE = "MiniCPM3-4B.Q4_K_M.gguf"
MODEL_NAME = "MiniCPM3-4B"
MODEL_PARAMS = "4B"


def _env(name: str, default: str = "") -> str:
    """Read DAKOS_CODE_<name>, falling back to the old MINICLAUDE_<name>."""
    return os.environ.get(f"DAKOS_CODE_{name}",
                          os.environ.get(f"MINICLAUDE_{name}", default))


def _env_int(name: str, default: int) -> int:
    try:
        return int(_env(name, str(default)))
    except ValueError:
        return default


def _find_model_file() -> Path:
    """Return the first existing copy of the GGUF file, else the default path.

    Candidates, in order:
    1. <backend>/models/MiniCPM3-4B.Q4_K_M.gguf  (download_model.py target)
    2. ~/workspace/models/minicpm-3-4b/MiniCPM3-4B.Q4_K_M.gguf
       (shared download location used by the background download)
    """
    candidates = [
        DEFAULT_MODEL_PATH,
        Path.home() / "workspace" / "models" / "minicpm-3-4b" / MODEL_FILE,
    ]
    # A file still being downloaded is not usable yet: the Q4_K_M file
    # is ~2.4 GB, so ignore any copy smaller than 2 GB.
    for candidate in candidates:
        if candidate.exists() and candidate.stat().st_size >= 2_000_000_000:
            return candidate
    return candidates[0]


_env_model = _env("MODEL").strip()
MODEL_PATH = Path(_env_model) if _env_model else _find_model_file()
N_CTX = _env_int("N_CTX", 8192)
N_THREADS = _env_int("N_THREADS", os.cpu_count() or 4)
N_GPU_LAYERS = _env_int("N_GPU_LAYERS", 0)
HOST = _env("HOST", "0.0.0.0")
PORT = _env_int("PORT", 8000)

# ---------------------------------------------------------------------------
# Model state (loaded once, guarded by a lock; llama.cpp is not thread-safe
# for concurrent generation, so /chat calls are serialised).
# ---------------------------------------------------------------------------
_llm: Any = None
_llm_error: Optional[str] = None
_lock = threading.Lock()


def _load_model() -> None:
    """Load the GGUF model. Never raises: failures are recorded in _llm_error."""
    global _llm, _llm_error
    if _llm is not None:
        return
    if not MODEL_PATH.exists():
        _llm_error = (
            f"Model file not found: {MODEL_PATH}. "
            f"Run `python download_model.py` in the backend folder, or set "
            f"DAKOS_CODE_MODEL to the path of {MODEL_FILE}."
        )
        return
    try:
        from llama_cpp import Llama
    except ImportError as exc:  # llama-cpp-python not installed
        _llm_error = (
            "llama-cpp-python is not installed. "
            "Run `pip install -r requirements.txt`. "
            f"({exc})"
        )
        return
    try:
        _llm = Llama(
            model_path=str(MODEL_PATH),
            n_ctx=N_CTX,
            n_threads=N_THREADS,
            n_gpu_layers=N_GPU_LAYERS,
            chat_format="chatml",
            verbose=False,
        )
    except Exception as exc:  # corrupt file, out of memory, ...
        _llm_error = f"Failed to load model {MODEL_PATH}: {exc}"
        _llm = None


@asynccontextmanager
async def lifespan(_app: FastAPI):
    _load_model()
    yield


app = FastAPI(title="Dakos Code backend", version="1.0.0", lifespan=lifespan)
app.add_middleware(
    CORSMiddleware,
    allow_origins=["*"],  # the Flutter app calls this API from the device
    allow_credentials=True,
    allow_methods=["*"],
    allow_headers=["*"],
)


# ---------------------------------------------------------------------------
# Schemas
# ---------------------------------------------------------------------------
class ChatMessage(BaseModel):
    role: Literal["system", "user", "assistant"]
    content: str


class ChatRequest(BaseModel):
    messages: list[ChatMessage] = Field(..., min_length=1)
    max_tokens: int = Field(default=1024, ge=1, le=8192)
    temperature: float = Field(default=0.7, ge=0.0, le=2.0)
    stream: bool = False


class ChatResponse(BaseModel):
    reply: str
    model: str = MODEL_NAME
    finish_reason: Optional[str] = None


# ---------------------------------------------------------------------------
# Helpers
# ---------------------------------------------------------------------------
def _require_model() -> Any:
    """Return the loaded model or raise a 503 with a helpful message."""
    _load_model()
    if _llm is None:
        raise HTTPException(status_code=503, detail=_llm_error or "Model not loaded")
    return _llm


def _to_llama_messages(messages: list[ChatMessage]) -> list[dict[str, str]]:
    return [{"role": m.role, "content": m.content} for m in messages]


def _generate(req: ChatRequest) -> dict[str, Any]:
    """One non-streaming generation. MiniCPM3 uses ChatML format."""
    llm = _require_model()
    with _lock:
        result = llm.create_chat_completion(
            messages=_to_llama_messages(req.messages),
            max_tokens=req.max_tokens,
            temperature=req.temperature,
        )
    choice = result["choices"][0]
    return {
        "reply": choice["message"]["content"],
        "model": MODEL_NAME,
        "finish_reason": choice.get("finish_reason"),
    }


async def _generate_stream(req: ChatRequest) -> AsyncGenerator[str, None]:
    """Streaming generation as Server-Sent Events."""
    llm = _require_model()
    with _lock:
        stream = llm.create_chat_completion(
            messages=_to_llama_messages(req.messages),
            max_tokens=req.max_tokens,
            temperature=req.temperature,
            stream=True,
        )
        for chunk in stream:
            delta = chunk["choices"][0].get("delta", {})
            token = delta.get("content")
            if token:
                yield f"data: {json.dumps({'token': token}, ensure_ascii=False)}\n\n"
    yield "data: [DONE]\n\n"


# ---------------------------------------------------------------------------
# Routes
# ---------------------------------------------------------------------------
@app.get("/")
def root() -> dict[str, Any]:
    return {
        "service": "Dakos Code backend",
        "model": MODEL_NAME,
        "model_params": MODEL_PARAMS,
        "model_repo": MODEL_REPO,
        "model_file": MODEL_FILE,
        "model_loaded": _llm is not None,
        "docs": "/docs",
    }


@app.get("/health")
def health() -> dict[str, Any]:
    _load_model()
    if _llm is not None:
        status = "ok"
    elif _llm_error:
        status = "model_missing" if "not found" in _llm_error else "error"
    else:
        status = "loading"
    return {
        "status": status,
        "model": MODEL_NAME,
        "model_params": MODEL_PARAMS,
        "model_loaded": _llm is not None,
        "model_path": str(MODEL_PATH),
        "detail": _llm_error,
    }


@app.get("/models")
def models() -> dict[str, Any]:
    return {
        "models": [
            {
                "id": MODEL_NAME,
                "params": MODEL_PARAMS,
                "repo": MODEL_REPO,
                "file": MODEL_FILE,
                "quantization": "Q4_K_M (GGUF, ~2.4 GB)",
                "context_window": N_CTX,
                "modalities": ["text"],  # text only, no image understanding
            }
        ]
    }


@app.post("/chat", response_model=ChatResponse)
def chat(req: ChatRequest):
    if req.stream:
        return StreamingResponse(
            _generate_stream(req),
            media_type="text/event-stream",
            headers={"Cache-Control": "no-cache", "X-Accel-Buffering": "no"},
        )
    return _generate(req)


if __name__ == "__main__":
    import uvicorn

    uvicorn.run(app, host=HOST, port=PORT)
