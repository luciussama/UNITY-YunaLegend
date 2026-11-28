"""Cold start unificado e enxuto para IAs — prioridade ao diario, 1 unica chamada (~100ms, ~1k tokens)."""

import argparse
from contextlib import closing
import json
from pathlib import Path
import sqlite3
import subprocess

ROOT = Path(__file__).resolve().parents[1]
DATABASE = ROOT / "docs" / "ia" / "diario.sqlite3"
PLAN_STATE = ROOT / "docs" / "ia" / "PLANO-25D-ESTADO.json"


def git_head_summary():
    try:
        branch = subprocess.check_output(
            ["git", "branch", "--show-current"], cwd=ROOT, text=True, stderr=subprocess.DEVNULL
        ).strip()
        head = subprocess.check_output(
            ["git", "log", "-1", "--oneline"], cwd=ROOT, text=True, stderr=subprocess.DEVNULL
        ).strip()
        return f"{branch} @ {head}"
    except Exception:
        return "git indisponivel"


def load_diary_and_registry(db_path, diary_limit):
    entries = []
    unclosed_plans = []
    open_jobs = []
    if not db_path.exists():
        return entries, unclosed_plans, open_jobs

    with closing(sqlite3.connect(db_path.resolve().as_uri() + "?mode=ro", uri=True, timeout=10)) as db:
        db.row_factory = sqlite3.Row
        rows = db.execute(
            "SELECT id, created_at, session, phase, action, plan_id FROM "
            "(SELECT id, created_at, session, phase, action, plan_id FROM entries ORDER BY id DESC LIMIT ?) "
            "ORDER BY id",
            (diary_limit,),
        ).fetchall()
        entries = [dict(r) for r in rows]

        unclosed = db.execute(
            "SELECT id, created_at, session, action FROM entries "
            "WHERE phase = 'planned' "
            "AND id NOT IN (SELECT plan_id FROM entries WHERE plan_id IS NOT NULL) "
            "ORDER BY id DESC LIMIT 10"
        ).fetchall()
        unclosed_plans = [dict(r) for r in unclosed]

        if db.execute("SELECT 1 FROM sqlite_master WHERE name='agent_jobs'").fetchone():
            job_rows = db.execute(
                "SELECT j.id, j.subject, j.session, j.created_at, "
                "COALESCE((SELECT e.state FROM agent_events e WHERE e.job_id = j.id ORDER BY e.id DESC LIMIT 1), 'iniciado') AS state, "
                "COALESCE((SELECT h.to_session FROM agent_handovers h WHERE h.job_id = j.id ORDER BY h.id DESC LIMIT 1), j.session) AS active_session "
                "FROM agent_jobs j ORDER BY j.id"
            ).fetchall()
            for jr in job_rows:
                if jr["state"] == "finalizado":
                    continue
                res = [
                    r["resource"]
                    for r in db.execute(
                        "SELECT resource FROM agent_resources WHERE job_id = ? ORDER BY resource",
                        (jr["id"],),
                    ).fetchall()
                ]
                open_jobs.append(
                    {
                        "id": jr["id"],
                        "subject": jr["subject"],
                        "session": jr["active_session"],
                        "state": jr["state"],
                        "resources": res,
                    }
                )
    return entries, unclosed_plans, open_jobs


def load_plan_summary(plan_path):
    if not plan_path.exists():
        return None
    state = json.loads(plan_path.read_text(encoding="utf-8"))
    tasks = state.get("tasks", [])
    by_id = {t["id"]: t for t in tasks}
    counts = {"accepted": 0, "review": 0, "active": 0, "pending": 0}
    for t in tasks:
        counts[t["status"]] = counts.get(t["status"], 0) + 1
    open_tasks = [
        f"{t['id']}({t['status']}, dono={t.get('owner', {}).get('session', '?')})"
        for t in tasks
        if t["status"] in {"active", "review"}
    ]
    ready = [
        t["id"]
        for t in tasks
        if t["status"] == "pending" and all(by_id[d]["status"] == "accepted" for d in t.get("depends_on", []))
    ]
    return {"counts": counts, "open_tasks": open_tasks, "ready": ready[:6]}


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--db", type=Path, default=DATABASE)
    parser.add_argument("--plan", type=Path, default=PLAN_STATE)
    parser.add_argument("--diary-limit", type=int, default=10)
    args = parser.parse_args(argv)

    entries, unclosed_plans, open_jobs = load_diary_and_registry(args.db, max(1, args.diary_limit))
    plan = load_plan_summary(args.plan)

    print(f"=== COLD START | {git_head_summary()} ===")
    print(f"\n[1. DIARIO RECENTE (ultimas {len(entries)} entradas — detalhe: python tools/ai_diary.py show --id <ID>)]")
    for e in entries:
        ts = (e["created_at"] or "")[:16].replace("T", " ")
        pid = f" [plan={e['plan_id']}]" if e["plan_id"] else ""
        print(f"  #{e['id']} | {ts} | {e['phase']:9s} | {e['session']} | {e['action']}{pid}")

    if unclosed_plans:
        print(f"\n[1b. PLANOS SEM RESULTADO ({len(unclosed_plans)} mais recentes)]")
        for p in unclosed_plans[:5]:
            ts = (p["created_at"] or "")[:16].replace("T", " ")
            print(f"  #{p['id']} | {ts} | {p['session']} | {p['action']}")

    print(f"\n[2. REGISTRO DE AGENTES ABERTOS ({len(open_jobs)})]")
    if not open_jobs:
        print("  (nenhum job aberto)")
    else:
        for j in open_jobs:
            res = ", ".join(j["resources"])
            print(f"  #{j['id']} | {j['state']} | {j['subject']} | dono={j['session']} | recursos=[{res}]")

    if plan:
        c = plan["counts"]
        print(
            f"\n[3. PLANO 2.5D] accepted={c['accepted']} review={c['review']} "
            f"active={c['active']} pending={c['pending']}"
        )
        if plan["open_tasks"]:
            print("  abertas: " + "; ".join(plan["open_tasks"]))
        if plan["ready"]:
            print("  prontas: " + ", ".join(plan["ready"]))

    print("\n[4. FASES ATIVAS] 1:Fase-Jogavel-Completa | 2:ToyRoom | 3:Arena | 4:BearChase | 5:Picnic | 6:DreamForest")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
