"""End-to-end flows against a fake Tripo server (no network)."""
import io
import json
import pathlib
import subprocess
import sys
import urllib.error
from typing import Any

import pytest

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[1]))
import tripo  # noqa: E402


class FakeTripo:
    """Answers urlopen calls; GET /tasks/<id> walks through the given status sequence."""

    def __init__(self, statuses: list[str], riggable: bool = True) -> None:
        self.statuses = list(statuses)
        self.riggable = riggable
        self.calls: list[tuple[str, str, Any]] = []

    def urlopen(self, req: Any, timeout: int = 0) -> io.BytesIO:
        path = req.full_url.replace(tripo.BASE_URL, "")
        body = json.loads(req.data.decode()) if req.data and req.headers.get("Content-type") == "application/json" else None
        self.calls.append((req.get_method(), path, body))
        assert req.headers["Authorization"] == "Bearer tsk_test"
        if path == "/files":
            return self._ok({"file_token": "file_1"})
        if req.get_method() == "POST":
            return self._ok({"task_id": "task_" + path.strip("/").replace("/", "_")})
        status = self.statuses.pop(0) if len(self.statuses) > 1 else self.statuses[0]
        output = {"model_url": "https://cdn.example/m.glb?sig=1", "riggable": self.riggable, "rig_type": "biped"}
        return self._ok({"status": status, "progress": 50, "output": output, "credits_consumed": 30})

    @staticmethod
    def _ok(data: dict[str, Any]) -> io.BytesIO:
        resp = io.BytesIO(json.dumps({"code": 0, "data": data}).encode())
        resp.__enter__ = lambda: resp  # type: ignore[method-assign]
        resp.__exit__ = lambda *a: None  # type: ignore[method-assign]
        return resp


@pytest.fixture
def fake_env(monkeypatch: pytest.MonkeyPatch, tmp_path: pathlib.Path) -> pathlib.Path:
    monkeypatch.setenv("TRIPO_API_KEY", "tsk_test")
    monkeypatch.setattr(tripo, "OUT_ROOT", tmp_path)
    monkeypatch.setattr(tripo.time, "sleep", lambda s: None)
    monkeypatch.setattr(tripo.subprocess, "run", fake_curl)
    return tmp_path


def fake_curl(cmd: list[str], check: bool = False) -> subprocess.CompletedProcess:
    """Stands in for curl: writes the file named after -o."""
    pathlib.Path(cmd[cmd.index("-o") + 1]).write_bytes(b"glb")
    return subprocess.CompletedProcess(cmd, 0)


def install(monkeypatch: pytest.MonkeyPatch, fake: FakeTripo) -> None:
    monkeypatch.setattr(tripo.urllib.request, "urlopen", fake.urlopen)


def test_text_flow_polls_downloads_and_logs(monkeypatch: pytest.MonkeyPatch, fake_env: pathlib.Path) -> None:
    fake = FakeTripo(["queued", "running", "success"])
    install(monkeypatch, fake)
    assert tripo.main(["text", "--prompt", "hero", "--name", "hero_v1"]) == 0
    assert (fake_env / "hero_v1" / "model_url.glb").read_bytes() == b"glb"
    assert json.loads((fake_env / "hero_v1" / "task.json").read_text())["status"] == "success"
    log = [json.loads(line) for line in (fake_env / "tasks.jsonl").read_text().splitlines()]
    assert log[0]["kind"] == "text_to_model" and log[0]["name"] == "hero_v1"


def test_failed_task_returns_error(monkeypatch: pytest.MonkeyPatch, fake_env: pathlib.Path,
                                   capsys: pytest.CaptureFixture[str]) -> None:
    install(monkeypatch, FakeTripo(["failed"]))
    assert tripo.main(["text", "--prompt", "hero", "--name", "bad"]) == 1
    assert "failed" in capsys.readouterr().err


def test_image_flow_uploads_then_generates(monkeypatch: pytest.MonkeyPatch, fake_env: pathlib.Path) -> None:
    img = fake_env / "concept.png"
    img.write_bytes(b"\x89PNG")
    fake = FakeTripo(["success"])
    install(monkeypatch, fake)
    assert tripo.main(["image", "--file", str(img), "--name", "img_v1"]) == 0
    assert fake.calls[0][1] == "/files"
    assert fake.calls[1][2]["input"] == "file_1"


def test_image_missing_file(fake_env: pathlib.Path) -> None:
    assert tripo.main(["image", "--file", str(fake_env / "nope.png"), "--name", "x"]) == 1


def test_rig_checks_then_rigs_with_mixamo_spec(monkeypatch: pytest.MonkeyPatch, fake_env: pathlib.Path) -> None:
    fake = FakeTripo(["success"])
    install(monkeypatch, fake)
    assert tripo.main(["rig", "task_model", "--name", "rig_v1"]) == 0
    rig_call = [c for c in fake.calls if c[1] == "/animations/rig"][0]
    assert rig_call[2]["spec"] == "mixamo" and rig_call[2]["rig_type"] == "biped"


def test_rig_refuses_unriggable_model(monkeypatch: pytest.MonkeyPatch, fake_env: pathlib.Path) -> None:
    install(monkeypatch, FakeTripo(["success"], riggable=False))
    assert tripo.main(["rig", "task_model", "--name", "rig_bad"]) == 1


def test_retarget_flow(monkeypatch: pytest.MonkeyPatch, fake_env: pathlib.Path) -> None:
    fake = FakeTripo(["success"])
    install(monkeypatch, fake)
    assert tripo.main(["retarget", "task_rig", "--anim", "preset:idle", "preset:walk", "--name", "anims"]) == 0
    assert fake.calls[0][2]["animations"] == ["preset:idle", "preset:walk"]


def test_status_with_download(monkeypatch: pytest.MonkeyPatch, fake_env: pathlib.Path) -> None:
    install(monkeypatch, FakeTripo(["success"]))
    assert tripo.main(["status", "task_x", "--download", "again"]) == 0
    assert (fake_env / "again" / "model_url.glb").exists()


def test_http_error_is_reported(monkeypatch: pytest.MonkeyPatch, fake_env: pathlib.Path,
                                capsys: pytest.CaptureFixture[str]) -> None:
    def boom(req: Any, timeout: int = 0) -> None:
        raise urllib.error.HTTPError(req.full_url, 401, "unauthorized", {}, io.BytesIO(b'{"message":"bad key"}'))
    monkeypatch.setattr(tripo.urllib.request, "urlopen", boom)
    assert tripo.main(["text", "--prompt", "hero", "--name", "x"]) == 1
    assert "HTTP 401" in capsys.readouterr().err


def test_timeout_mentions_status_command(monkeypatch: pytest.MonkeyPatch, fake_env: pathlib.Path,
                                         capsys: pytest.CaptureFixture[str]) -> None:
    install(monkeypatch, FakeTripo(["running"]))
    monkeypatch.setattr(tripo, "TIMEOUT_SECONDS", -1)
    assert tripo.main(["text", "--prompt", "hero", "--name", "slow"]) == 1
    assert "status task_" in capsys.readouterr().err


def test_rig_defaults_to_fbx_output(monkeypatch: pytest.MonkeyPatch, fake_env: pathlib.Path) -> None:
    fake = FakeTripo(["success"])
    install(monkeypatch, fake)
    assert tripo.main(["rig", "task_model", "--name", "rig_fbx"]) == 0
    rig_call = [c for c in fake.calls if c[1] == "/animations/rig"][0]
    assert rig_call[2]["out_format"] == "fbx"


def test_convert_requests_fbx(monkeypatch: pytest.MonkeyPatch, fake_env: pathlib.Path) -> None:
    fake = FakeTripo(["success"])
    install(monkeypatch, fake)
    assert tripo.main(["convert", "task_model", "--name", "prop_fbx"]) == 0
    assert fake.calls[0][1] == "/models/convert"
    assert fake.calls[0][2] == {"input": "task_model", "format": "FBX"}


def test_text_to_image_flow(monkeypatch: pytest.MonkeyPatch, fake_env: pathlib.Path) -> None:
    fake = FakeTripo(["success"])
    install(monkeypatch, fake)
    assert tripo.main(["t2i", "--prompt", "a lake", "--size", "3584x1536", "--name", "bg"]) == 0
    assert fake.calls[0][1] == "/generation/text-to-image"
    assert fake.calls[0][2] == {"prompt": "a lake", "model": "seedream_v4", "size": "3584x1536", "output_format": "png"}


def test_balance_prints_usd(monkeypatch: pytest.MonkeyPatch, fake_env: pathlib.Path,
                            capsys: pytest.CaptureFixture[str]) -> None:
    fake = FakeTripo(["success"])
    install(monkeypatch, fake)
    assert tripo.main(["balance"]) == 0
    assert fake.calls[0][:2] == ("GET", "/account/balance")


def test_failed_download_says_how_to_retry(monkeypatch: pytest.MonkeyPatch, fake_env: pathlib.Path) -> None:
    monkeypatch.setattr(tripo.subprocess, "run", lambda cmd, check=False: subprocess.CompletedProcess(cmd, 18))
    with pytest.raises(tripo.TripoError, match="--download"):
        tripo.download({"output": {"image": "https://cdn.example/a.jpg"}}, "img")
