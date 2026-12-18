"""Valeurs de référence du planificateur FSRS (EnglishBridge).

Rejoue des séquences de notes figées avec py-fsrs, l'implémentation officielle,
et écrit fsrs-reference.json, que FsrsSchedulerTests compare au portage C#.

Régénérer (après un changement de version de FSRS) :
    python3 -m venv .venv && .venv/bin/pip install -r requirements.txt
    .venv/bin/python generate_reference.py
"""

import json
from datetime import datetime, timedelta, timezone
from pathlib import Path

from fsrs import Card, Rating, Scheduler, State

# Réglages de py-fsrs par défaut, sans aléa d'espacement (spec revision-fsrs, R1).
scheduler = Scheduler(enable_fuzzing=False)
start = datetime(2026, 1, 5, 8, 0, tzinfo=timezone.utc)

AGAIN, HARD, GOOD, EASY = 1, 2, 3, 4

# Chaque pas : (note, moment de la réponse). Le moment est "due" (à l'échéance),
# ("due", secondes) décalé de l'échéance, ou ("after", secondes) après la réponse précédente.
SEQUENCES = {
    "good_all_the_way": [(GOOD, "due")] * 8,
    "easy_first": [(EASY, "due")] + [(GOOD, "due")] * 5,
    "hard_in_learning": [(HARD, "due"), (HARD, "due"), (GOOD, "due"), (GOOD, "due"), (HARD, "due"), (GOOD, "due")],
    "again_in_learning": [(AGAIN, "due"), (AGAIN, "due"), (GOOD, "due"), (GOOD, "due"), (GOOD, "due")],
    "lapse_and_relearn": [(GOOD, "due"), (GOOD, "due"), (GOOD, "due"), (GOOD, "due"), (AGAIN, "due"),
                          (HARD, "due"), (GOOD, "due"), (GOOD, "due"), (EASY, "due")],
    "late_reviews": [(GOOD, "due"), (GOOD, "due"), (GOOD, ("due", 20 * 86400)), (GOOD, ("due", 90 * 86400)),
                     (AGAIN, ("due", 200 * 86400)), (GOOD, "due"), (GOOD, "due")],
    "early_reviews": [(GOOD, "due"), (GOOD, "due"), (GOOD, ("after", 3600)), (EASY, ("after", 2 * 86400)),
                      (GOOD, ("after", 86400)), (HARD, "due")],
    "same_day_in_review": [(EASY, "due"), (GOOD, ("after", 600)), (AGAIN, ("after", 600)), (GOOD, "due"), (GOOD, "due")],
    "easy_streak_to_max": [(EASY, "due")] * 14,
    "hard_streak": [(GOOD, "due"), (GOOD, "due")] + [(HARD, "due")] * 8,
    "mixed": [(GOOD, "due"), (AGAIN, "due"), (GOOD, "due"), (GOOD, "due"), (EASY, "due"), (HARD, "due"),
              (AGAIN, "due"), (AGAIN, "due"), (GOOD, "due"), (GOOD, "due"), (GOOD, "due")],
    "relearn_late": [(GOOD, "due"), (GOOD, "due"), (GOOD, "due"), (AGAIN, "due"), (GOOD, ("due", 5 * 86400)),
                     (GOOD, "due")],
}


def iso(moment: datetime | None) -> str | None:
    return None if moment is None else moment.isoformat().replace("+00:00", "Z")


def snapshot(card: Card) -> dict:
    return {
        "state": State(card.state).name,
        "step": card.step,
        "stability": card.stability,
        "difficulty": card.difficulty,
        "due": iso(card.due),
        "last_review": iso(card.last_review),
    }


def preview(card: Card, now: datetime) -> dict:
    return {
        Rating(rating).name: int((scheduler.review_card(card, Rating(rating), now)[0].due - now).total_seconds())
        for rating in (AGAIN, HARD, GOOD, EASY)
    }


def replay(steps: list) -> list:
    card = Card(card_id=1, due=start)
    previous = start
    reviews = []
    for rating, moment in steps:
        if moment == "due":
            now = card.due
        elif moment[0] == "due":
            now = card.due + timedelta(seconds=moment[1])
        else:
            now = previous + timedelta(seconds=moment[1])
        intervals = preview(card, now)
        card, _ = scheduler.review_card(card, Rating(rating), now)
        reviews.append({"rating": Rating(rating).name, "reviewed_at": iso(now), "intervals": intervals, "after": snapshot(card)})
        previous = now
    return reviews


reference = {
    "generator": "py-fsrs 6.3.4, enable_fuzzing=False",
    "start": iso(start),
    "sequences": {name: replay(steps) for name, steps in SEQUENCES.items()},
}
Path(__file__).with_name("fsrs-reference.json").write_text(json.dumps(reference, indent=1) + "\n", encoding="utf-8")
