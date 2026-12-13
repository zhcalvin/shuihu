#!/usr/bin/env python3
"""Minimal Tripo 3D API client for the Shuihu art pipeline (stdlib only).

The API key is never stored in the repo. It is read from the TRIPO_API_KEY environment
variable, or from ~/.config/tripo/api_key (chmod 600).

Examples:
  python3 tools/tripo/tripo.py text --prompt-file tools/tripo/prompts/wusong.txt --name wusong_v1
  python3 tools/tripo/tripo.py image --file concept.png --name wusong_v2
  python3 tools/tripo/tripo.py rig <model_task_id> --name wusong_v1_rig
  python3 tools/tripo/tripo.py retarget <rig_task_id> --anim preset:idle preset:walk --name wusong_v1_anims
  python3 tools/tripo/tripo.py convert <model_task_id> --name prop_fbx      # GLB -> FBX for Unity
  python3 tools/tripo/tripo.py t2i --prompt-file bg.txt --size 3584x1536 --name stage_bg
  python3 tools/tripo/tripo.py status <task_id>
  python3 tools/tripo/tripo.py balance
Add --dry-run to print the request without sending it (no key needed).
Outputs go to Artifacts/models/<name>/ (git-ignored); every task is logged to Artifacts/models/tasks.jsonl.
"""
import argparse
import json
import os
import pathlib
import subprocess
import sys
import time
import urllib.error
import urllib.request
import uuid
from typing import Any

BASE_URL = "https://openapi.tripo3d.ai/v3"
DEFAULT_MODEL = "v3.1-20260211"
RIG_MODEL = "v3.0-20260909"
IMAGE_MODEL = "seedream_v4"
POLL_SECONDS = 2.5
TIMEOUT_SECONDS = 15 * 60
DONE_STATES = {"success", "failed", "cancelled", "banned", "expired"}
REPO = pathlib.Path(__file__).resolve().parents[2]
OUT_ROOT = REPO / "Artifacts" / "models"
KEY_FILE = pathlib.Path.home() / ".config" / "tripo" / "api_key"


class TripoError(RuntimeError):
    pass


def api_key() -> str:
    key = os.environ.get("TRIPO_API_KEY", "").strip()
    if not key and KEY_FILE.is_file():
        key = KEY_FILE.read_text(encoding="utf-8").strip()
    if not key:
        raise TripoError(f"No API key: set TRIPO_API_KEY or put the key in {KEY_FILE}")
    return key


def request(method: str, path: str, body: dict[str, Any] | None = None, *, dry_run: bool = False,
            files: tuple[str, str] | None = None) -> dict[str, Any]:
    url = BASE_URL + path
    if dry_run:
        print(json.dumps({"method": method, "url": url, "body": body, "files": files}, ensure_ascii=False, indent=2))
        return {"task_id": "dry-run"}
    headers = {"Authorization": "Bearer " + api_key()}
    data = None
    if files:
        boundary = uuid.uuid4().hex
        field, file_path = files
        content = pathlib.Path(file_path).read_bytes()
        mime = "image/png" if file_path.lower().endswith(".png") else "image/jpeg"
        data = (f"--{boundary}\r\nContent-Disposition: form-data; name=\"{field}\"; "
                f"filename=\"{pathlib.Path(file_path).name}\"\r\nContent-Type: {mime}\r\n\r\n").encode()
        data += content + f"\r\n--{boundary}--\r\n".encode()
        headers["Content-Type"] = "multipart/form-data; boundary=" + boundary
    elif body is not None:
        data = json.dumps(body).encode()
        headers["Content-Type"] = "application/json"
    req = urllib.request.Request(url, data=data, headers=headers, method=method)
    try:
        with urllib.request.urlopen(req, timeout=60) as resp:
            payload = json.loads(resp.read().decode())
    except urllib.error.HTTPError as e:
        detail = e.read().decode(errors="replace")[:500]
        raise TripoError(f"{method} {path} -> HTTP {e.code}: {detail}") from None
    if payload.get("code") != 0:
        raise TripoError(f"{method} {path} -> {json.dumps(payload, ensure_ascii=False)[:500]}")
    return payload.get("data", {})


def log_task(kind: str, name: str, task_id: str, extra: dict[str, Any]) -> None:
    OUT_ROOT.mkdir(parents=True, exist_ok=True)
    entry = {"time": time.strftime("%Y-%m-%dT%H:%M:%S"), "kind": kind, "name": name, "task_id": task_id, **extra}
    with (OUT_ROOT / "tasks.jsonl").open("a", encoding="utf-8") as f:
        f.write(json.dumps(entry, ensure_ascii=False) + "\n")


def wait(task_id: str) -> dict[str, Any]:
    deadline = time.time() + TIMEOUT_SECONDS
    while True:
        data = request("GET", f"/tasks/{task_id}")
        status = data.get("status", "?")
        print(f"  {task_id}: {status} {data.get('progress', '')}", file=sys.stderr)
        if status in DONE_STATES:
            if status != "success":
                raise TripoError(f"Task {task_id} ended with status '{status}': {json.dumps(data)[:400]}")
            return data
        if time.time() > deadline:
            raise TripoError(f"Task {task_id} still '{status}' after {TIMEOUT_SECONDS}s; check later with: status {task_id}")
        time.sleep(POLL_SECONDS)


def download(data: dict[str, Any], name: str) -> list[str]:
    out_dir = OUT_ROOT / name
    out_dir.mkdir(parents=True, exist_ok=True)
    saved = []
    for key, url in (data.get("output") or {}).items():
        if not isinstance(url, str) or not url.startswith("https://"):
            continue
        suffix = pathlib.Path(url.split("?")[0]).suffix or ".bin"
        target = out_dir / f"{key}{suffix}"
        result = subprocess.run(download_command(url, target), check=False)
        if result.returncode != 0:
            raise TripoError(f"Download of {key} failed (curl exit {result.returncode}); retry with: status <task_id> --download {name}")
        saved.append(str(target))
    (out_dir / "task.json").write_text(json.dumps(data, ensure_ascii=False, indent=2), encoding="utf-8")
    return saved


def download_command(url: str, target: pathlib.Path) -> list[str]:
    """curl that resumes a partial file and retries: big images over a slow link often drop midway."""
    return ["curl", "--fail", "--silent", "--show-error", "--location", "--retry", "8", "--retry-all-errors",
            "--retry-delay", "3", "--speed-limit", "1000", "--speed-time", "60", "-C", "-", "-o", str(target), url]


def run_task(kind: str, path: str, body: dict[str, Any], name: str, dry_run: bool) -> None:
    created = request("POST", path, body, dry_run=dry_run)
    task_id = created.get("task_id")
    if dry_run:
        return
    if not task_id:
        raise TripoError(f"No task_id in response: {created}")
    print(f"{kind} task {task_id}", file=sys.stderr)
    log_task(kind, name, task_id, {"body": body})
    data = wait(task_id)
    for path_saved in download(data, name):
        print(path_saved)
    print(f"task_id={task_id}  credits={data.get('credits_consumed', '?')}")


def build_text_body(prompt: str, model: str, face_limit: int, negative: str = "") -> dict[str, Any]:
    if not prompt.strip():
        raise TripoError("Give --prompt or --prompt-file")
    body: dict[str, Any] = {"prompt": prompt.strip()[:1024], "model": model, "texture": True, "pbr": True,
                            "face_limit": face_limit}
    if negative:
        body["negative_prompt"] = negative[:255]
    return body


IMAGE_FORMATS = ("png", "jpeg")


def build_image_body(prompt: str, model: str, size: str, output_format: str = "png") -> dict[str, Any]:
    if not prompt.strip():
        raise TripoError("Give --prompt or --prompt-file")
    if output_format not in IMAGE_FORMATS:
        raise TripoError(f"Image format must be one of {IMAGE_FORMATS}, not '{output_format}'")
    return {"prompt": prompt.strip()[:2000], "model": model, "size": size, "output_format": output_format}


def read_prompt(a: argparse.Namespace) -> str:
    return pathlib.Path(a.prompt_file).read_text(encoding="utf-8") if a.prompt_file else (a.prompt or "")


def build_retarget_body(task_id: str, anims: list[str]) -> dict[str, Any]:
    if not 1 <= len(anims) <= 5:
        raise TripoError("Pass 1 to 5 --anim presets")
    body: dict[str, Any] = {"input": task_id, "out_format": "fbx", "animate_in_place": True}
    body.update({"animation": anims[0]} if len(anims) == 1 else {"animations": list(anims)})
    return body


def cmd_text(a: argparse.Namespace) -> None:
    body = build_text_body(read_prompt(a), a.model, a.face_limit, a.negative)
    run_task("text_to_model", "/generation/text-to-model", body, a.name, a.dry_run)


def cmd_image(a: argparse.Namespace) -> None:
    if not pathlib.Path(a.file).is_file():
        raise TripoError(f"Image not found: {a.file}")
    token = request("POST", "/files", files=("file", a.file), dry_run=a.dry_run).get("file_token", "dry-run")
    body = {"input": token, "model": a.model, "texture": True, "pbr": True, "face_limit": a.face_limit}
    run_task("image_to_model", "/generation/image-to-model", body, a.name, a.dry_run)


def cmd_rig(a: argparse.Namespace) -> None:
    check = request("POST", "/animations/rig-check", {"input": a.task_id}, dry_run=a.dry_run)
    if not a.dry_run:
        result = wait(check["task_id"])
        out = result.get("output") or {}
        print(f"rig-check: riggable={out.get('riggable')} rig_type={out.get('rig_type')}", file=sys.stderr)
        if out.get("riggable") is False:
            raise TripoError("Tripo says this model can't be rigged; regenerate in an A-pose / T-pose")
    body = {"input": a.task_id, "model": RIG_MODEL, "rig_type": "biped", "spec": "mixamo", "out_format": a.format}
    run_task("rig", "/animations/rig", body, a.name, a.dry_run)


def cmd_retarget(a: argparse.Namespace) -> None:
    body = build_retarget_body(a.task_id, a.anim)
    run_task("retarget", "/animations/retarget", body, a.name, a.dry_run)


def cmd_convert(a: argparse.Namespace) -> None:
    run_task("convert", "/models/convert", {"input": a.task_id, "format": a.format}, a.name, a.dry_run)


def cmd_t2i(a: argparse.Namespace) -> None:
    body = build_image_body(read_prompt(a), a.model, a.size, a.format)
    run_task("text_to_image", "/generation/text-to-image", body, a.name, a.dry_run)


def cmd_balance(a: argparse.Namespace) -> None:
    data = request("GET", "/account/balance", dry_run=a.dry_run)
    print(f"balance: ${data.get('balance_amount', '?')} ({data.get('balance', '?')} credits), "
          f"frozen: ${data.get('frozen_amount', '?')}")


def cmd_status(a: argparse.Namespace) -> None:
    data = request("GET", f"/tasks/{a.task_id}", dry_run=a.dry_run)
    print(json.dumps(data, ensure_ascii=False, indent=2))
    if a.download and data.get("status") == "success":
        for p in download(data, a.download):
            print(p)


def main(argv: list[str] | None = None) -> int:
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("--dry-run", action="store_true", help="print requests instead of sending them")
    sub = p.add_subparsers(dest="cmd", required=True)

    t = sub.add_parser("text", help="text to 3D model")
    t.add_argument("--prompt")
    t.add_argument("--prompt-file")
    t.add_argument("--negative", default="")
    t.add_argument("--model", default=DEFAULT_MODEL)
    t.add_argument("--face-limit", type=int, default=40000)
    t.add_argument("--name", required=True)
    t.set_defaults(func=cmd_text)

    i = sub.add_parser("image", help="image (concept art) to 3D model")
    i.add_argument("--file", required=True)
    i.add_argument("--model", default=DEFAULT_MODEL)
    i.add_argument("--face-limit", type=int, default=40000)
    i.add_argument("--name", required=True)
    i.set_defaults(func=cmd_image)

    r = sub.add_parser("rig", help="auto-rig a generated model (Mixamo-compatible biped skeleton)")
    r.add_argument("task_id")
    r.add_argument("--name", required=True)
    r.add_argument("--format", choices=["fbx", "glb"], default="fbx")
    r.set_defaults(func=cmd_rig)

    c = sub.add_parser("convert", help="convert a generated model (e.g. GLB -> FBX for Unity)")
    c.add_argument("task_id")
    c.add_argument("--format", choices=["FBX", "OBJ", "USDZ", "GLTF"], default="FBX")
    c.add_argument("--name", required=True)
    c.set_defaults(func=cmd_convert)

    g = sub.add_parser("t2i", help="text to image (backgrounds, textures, concept art)")
    g.add_argument("--prompt")
    g.add_argument("--prompt-file")
    g.add_argument("--model", default=IMAGE_MODEL)
    g.add_argument("--size", default="2048x2048")
    g.add_argument("--format", choices=IMAGE_FORMATS, default="png", help="requested format; seedream may still return PNG")
    g.add_argument("--name", required=True)
    g.set_defaults(func=cmd_t2i)

    b = sub.add_parser("balance", help="show the remaining account balance")
    b.set_defaults(func=cmd_balance)

    rt = sub.add_parser("retarget", help="apply preset animations to a rigged model")
    rt.add_argument("task_id")
    rt.add_argument("--anim", nargs="+", required=True)
    rt.add_argument("--name", required=True)
    rt.set_defaults(func=cmd_retarget)

    s = sub.add_parser("status", help="show a task (and optionally download its outputs)")
    s.add_argument("task_id")
    s.add_argument("--download", metavar="NAME")
    s.set_defaults(func=cmd_status)

    a = p.parse_args(argv)
    if hasattr(a, "name") and a.name and not all(c.isalnum() or c in "_-" for c in a.name):
        p.error("--name may only contain letters, digits, '_' and '-'")
    try:
        a.func(a)
    except TripoError as e:
        print("error: " + str(e), file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
