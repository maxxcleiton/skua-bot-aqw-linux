#!/usr/bin/env python3
"""Quick read-only status summary for Skua-Linux services, Bengt, and alts."""

import glob
import json
import shutil
import subprocess
from pathlib import Path

CONFIG = Path("/home/max/.config/Skua")
FROSTVALE = CONFIG / "frostvale_state"
MEMBER = CONFIG / "member_state"
GRIMSKULL_MAX_REP = 302500


def svc_state(unit: str) -> str:
    res = subprocess.run(
        ["systemctl", "--user", "is-active", unit],
        capture_output=True,
        text=True,
    )
    return res.stdout.strip() or "unknown"


def load_json(path: Path):
    try:
        return json.loads(path.read_text(encoding="utf-8"))
    except Exception:
        return None


def main() -> None:
    print("=== SERVIÇOS & DISCO ===")
    for u in (
        "skua-bengt-progression.service",
        "skua-frostvale.service",
        "skua-logrotate.timer",
    ):
        print(f"  {u}: {svc_state(u)}")

    total, used, free = shutil.disk_usage("/")
    pct = (used / total) * 100
    print(f"  disco (/): {free // (1024**3)}G livres ({pct:.0f}% usado)")

    print("\n=== BENGT (Lich / Grimgaol) ===")
    bl = load_json(MEMBER / "bengt-live.json")
    if bl:
        rep = bl.get("grimskull_total_rep", 0)
        rem = max(0, GRIMSKULL_MAX_REP - rep)
        print(
            f"  fase: {bl.get('phase')} ({bl.get('status')}) | "
            f"mapa: {bl.get('map')} / {bl.get('cell')} | "
            f"classe: {bl.get('class_name')} ({bl.get('hp')}/{bl.get('max_hp')})"
        )
        print(
            f"  boss: {bl.get('boss')} ({bl.get('boss_hp')} HP) | "
            f"rep_boost: {bl.get('rep_boost_active')} | "
            f"lich_owned: {bl.get('lich_owned')} ({bl.get('lich_class_points')} CP)"
        )
        print(
            f"  Grimskull: Rank {bl.get('grimskull_rank')} — "
            f"{rep:,} / {GRIMSKULL_MAX_REP:,} REP (faltam {rem:,})"
        )
        print(f"  atualizado: {bl.get('observed_at')}")
    else:
        print("  bengt-live.json indisponível")

    print("\n=== FILA ONLINE ===")
    rs = load_json(FROSTVALE / "runner-state.json")
    if rs:
        print(
            f"  online: {rs.get('online_clients')}/{rs.get('max_online')} "
            f"| externos: {rs.get('external_clients')}"
        )
        for job in rs.get("jobs", []):
            leader = f" -> {job['leader']}" if job.get("leader") else ""
            print(f"  - {job.get('account')}: {job.get('phase')}{leader} (PID {job.get('pid')})")
    else:
        print("  runner-state.json indisponível")

    print("\n=== PROGRESSO DAS CONTAS ===")
    for p in sorted(glob.glob(str(FROSTVALE / "*.json"))):
        name = Path(p).name
        if "runner" in name or "bengt-support" in name:
            continue
        d = load_json(Path(p))
        if not d:
            continue
        acc = d.get("account") or Path(p).stem
        pt = d.get("preparation_targets") or {}
        if d.get("status") == "running" or acc in ("rafaelx99", "rafaelxbr999", "ashanyaa"):
            todo = [k for k, v in pt.items() if not v]
            done_n = sum(1 for v in pt.values() if v)
            print(
                f"  {acc:18s} | {d.get('phase')}:{d.get('status')} | "
                f"prep {done_n}/{len(pt)} | falta: {todo}"
            )


if __name__ == "__main__":
    main()
