import pathlib
import sys

import pytest

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[1]))
import tripo  # noqa: E402


def test_text_body_trims_and_limits_prompt() -> None:
    body = tripo.build_text_body("  " + "x" * 2000 + "  ", "m", 30000, "n" * 300)
    assert len(body["prompt"]) == 1024
    assert len(body["negative_prompt"]) == 255
    assert body["texture"] and body["pbr"] and body["face_limit"] == 30000


def test_text_body_rejects_empty_prompt() -> None:
    with pytest.raises(tripo.TripoError):
        tripo.build_text_body("   ", "m", 1000)


@pytest.mark.parametrize("anims,key", [(["preset:idle"], "animation"), (["preset:idle", "preset:walk"], "animations")])
def test_retarget_body_single_vs_batch(anims: list[str], key: str) -> None:
    body = tripo.build_retarget_body("t1", anims)
    assert key in body and body["out_format"] == "fbx"


@pytest.mark.parametrize("count", [0, 6])
def test_retarget_body_rejects_bad_count(count: int) -> None:
    with pytest.raises(tripo.TripoError):
        tripo.build_retarget_body("t1", ["preset:idle"] * count)


def test_missing_key_is_a_clear_error(monkeypatch: pytest.MonkeyPatch, tmp_path: pathlib.Path) -> None:
    monkeypatch.delenv("TRIPO_API_KEY", raising=False)
    monkeypatch.setattr(tripo, "KEY_FILE", tmp_path / "none")
    with pytest.raises(tripo.TripoError, match="No API key"):
        tripo.api_key()


def test_key_read_from_file(monkeypatch: pytest.MonkeyPatch, tmp_path: pathlib.Path) -> None:
    monkeypatch.delenv("TRIPO_API_KEY", raising=False)
    key_file = tmp_path / "api_key"
    key_file.write_text("tsk_example\n")
    monkeypatch.setattr(tripo, "KEY_FILE", key_file)
    assert tripo.api_key() == "tsk_example"


def test_dry_run_sends_nothing(monkeypatch: pytest.MonkeyPatch, capsys: pytest.CaptureFixture[str]) -> None:
    monkeypatch.delenv("TRIPO_API_KEY", raising=False)
    assert tripo.main(["--dry-run", "text", "--prompt", "a hero", "--name", "dry"]) == 0
    assert "text-to-model" in capsys.readouterr().out


def test_name_must_be_safe() -> None:
    with pytest.raises(SystemExit):
        tripo.main(["--dry-run", "text", "--prompt", "x", "--name", "../evil"])


def test_image_body_rejects_empty_prompt() -> None:
    with pytest.raises(tripo.TripoError):
        tripo.build_image_body("  ", "seedream_v4", "2K")


def test_image_body_defaults_to_png_and_accepts_jpeg() -> None:
    assert tripo.build_image_body("ink", "seedream_v4", "2K")["output_format"] == "png"
    assert tripo.build_image_body("ink", "seedream_v4", "2K", "jpeg")["output_format"] == "jpeg"


def test_image_body_rejects_unknown_format() -> None:
    with pytest.raises(tripo.TripoError):
        tripo.build_image_body("ink", "seedream_v4", "2K", "gif")


def test_t2i_cli_passes_the_format(capsys: pytest.CaptureFixture[str]) -> None:
    tripo.main(["--dry-run", "t2i", "--prompt", "ink", "--format", "jpeg", "--name", "x"])
    assert '"output_format": "jpeg"' in capsys.readouterr().out


def test_download_command_resumes_and_retries(tmp_path: pathlib.Path) -> None:
    cmd = tripo.download_command("https://cdn.example/a.jpg?sig=1", tmp_path / "a.jpg")
    assert cmd[0] == "curl"
    assert "-C" in cmd and "--retry" in cmd and "--fail" in cmd
    assert cmd[cmd.index("--speed-limit") + 1] == "1000"  # a stalled connection is dropped and resumed
    assert cmd[-1] == "https://cdn.example/a.jpg?sig=1"
