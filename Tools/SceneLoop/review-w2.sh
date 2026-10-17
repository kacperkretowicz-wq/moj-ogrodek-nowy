#!/bin/bash
# W2 only, in this dedicated worktree. No live Editor, license-file access or merge.
# Every Unity invocation goes through the existing shared flock + RAM>4G guard.
set -euo pipefail
review_root=$(cd "$(dirname "$0")/../.." && pwd)
review_out=${1:-/workspace/koordynacja/review/w2-budowa/odbior}
cd "$review_root"
if [ -e "$review_out" ]; then
  echo "Katalog odbioru już istnieje. Podaj nowy, aby zachować poprzednie dowody." >&2
  exit 2
fi
mkdir -p "$review_out"
review_out=$(cd "$review_out" && pwd)
export PYTHONDONTWRITEBYTECODE=1
if grep -q '"kontrakt": "W2-r17-wg-zdjecia"' Tools/SceneLoop/W2/Composition/w2.plan.json; then
  # r17 (mapa wg zdjęcia właściciela): własna kontrola danych; lintery r12–r16 dotyczą poprzedniego układu.
  python3 Tools/SceneLoop/W2/r17/verify17.py > "$review_out/r17-verify.log"
else
python3 Tools/SceneLoop/W2/quality_r16.py "$review_out/r16-landscape-lint.json" > "$review_out/r16-landscape-lint.log"
python3 Tools/SceneLoop/W2/quality_r14.py "$review_out/r14-natural-lint.json" > "$review_out/r14-natural-lint.log"
python3 Tools/SceneLoop/W2/quality_r13.py "$review_out/r13-zone-lint.json" > "$review_out/r13-zone-lint.log"
python3 Tools/SceneLoop/W2/quality_r12.py "$review_out/r12-contact-lint.json" > "$review_out/r12-contact-lint.log"
python3 Tools/SceneLoop/W2/verify.py "$review_out/geometry.json" > "$review_out/geometry.log"
fi
SCENELINT_OUT="$review_out/csharp-bin" Tools/SceneLint/build.sh \
  Tools/SceneLoop/W2/Composition/w2.plan.json Tools/SceneLoop/W2/Composition/w2.registry.json \
  --json="$review_out/PlanLogicValidator.json" > "$review_out/plan-logic.log" 2>&1
python3 Tools/SceneLoop/W2/Validation/Tools/SceneLogicLint/scene_logic_lint.py \
  --plan Tools/SceneLoop/W2/Composition/w2.plan.json --rejestr Tools/SceneLoop/W2/Composition/w2.registry.json \
  --json "$review_out/SceneLogicLint.json" > "$review_out/scene-logic-lint.log" 2>&1
python3 Tools/SceneLoop/W2/Validation/Tools/KorpusWpadek/run_corpus.py \
  --json "$review_out/korpus14.json" > "$review_out/korpus14.log" 2>&1
UPM_CACHE_ROOT=${UPM_CACHE_ROOT:-/tmp/w2-review-upm} LP_NUM_THREADS=1 MALLOC_ARENA_MAX=2 HOME=/home/box \
  Tools/SceneLoop/review-batch.sh "$review_out/editmode.log" -job-worker-count 1 \
  -runTests -testPlatform EditMode -testFilter "W2FarmGeneratorTests|W2R17Tests" -testResults "$review_out/editmode.xml"
UPM_CACHE_ROOT=${UPM_CACHE_ROOT:-/tmp/w2-review-upm} LP_NUM_THREADS=1 MALLOC_ARENA_MAX=2 HOME=/home/box \
  Tools/SceneLoop/review-batch.sh "$review_out/render.log" -job-worker-count 1 \
  -executeMethod Ember.W2Farm.W2ReviewRunner.Run -w2Out "$review_out"
python3 Tools/SceneLoop/W2/finish_review.py "$review_out" > "$review_out/odbior.log" 2>&1
cat "$review_out/odbior.log"
