// Pozostałe grupy P0 (2–4) + recenzje + poprawki — skrypt dla narzędzia Workflow w Claude Code.
// Grupa 1 (Kronika, zapis, seed) jest już w commicie 9a53e9b. Opis po polsku: PRZEKAZANIE_2026-10-20.md, sekcja 4.
// Uruchomienie: Workflow({ script: <treść tego pliku> }) z katalogu, w którym repo leży w REPO (popraw ścieżkę niżej).
export const meta = {
  name: 'p0-grywalnosc',
  description: 'Implement P0 playability/logic fixes for Mój Ogródek in 4 sequential groups, then independent reviews and a fix pass',
  phases: [
    { title: 'Wdrozenie', detail: '4 grupy poprawek po kolei w jednym drzewie roboczym' },
    { title: 'Recenzja', detail: '3 niezależne recenzje: kompilacja/Unity, logika gry, testy i ekonomia' },
    { title: 'Poprawki', detail: 'weryfikacja i naprawa potwierdzonych uwag' },
  ],
}

const REPO = '/home/claude/moj-ogrodek-nowy'
// Narzędzie z repo; przed startem raz: Tools/KompilacjaOffline/przygotuj.sh
const HARNESS = REPO + '/Tools/KompilacjaOffline'

const CONTEXT = `
You are working on the Unity 6 (6000.6.5f1) mobile game "Mój Ogródek" (cozy gardening game, Polish UI) in the git repo ${REPO},
branch claude/project-thread-572om5 (already checked out; group 1 'Kronika, zapis i seed' is already committed there — commit 9a53e9b). There is NO Unity editor in this environment.

HARD RULES
- Do NOT call any mcp__hearthbot__ tools. Do NOT push. Do NOT open PRs. Do NOT switch branches.
- Do not touch the protected T02 scene Assets/Scenes/MojOgrodekSprite.unity (and its T02 data). Changes to how a NEW MAP PROFILE starts go in code (map-profile start path), not in that scene.
- Assets/Scenes/Mapa/MapaOgrodu.unity may only get minimal, surgical YAML scalar edits (e.g. one int), and ONLY together with the matching change in the generator source under Tools/ (Tools/Mapa/*.py / *.json or Tools/SceneLoop/W2/Source/r8/*.json) so a regeneration keeps it. Never run Tools/Mapa/unity.py without --tylko-ui. Prefer runtime code over scene edits when equivalent.
- No new packages, no binary asset changes, no mass changes of scale/pivots/PPU/parents.
- Match the surrounding code style exactly: NativeGarden.cs and Garden*.cs use dense one-line C# with few comments; Assets/Scripts/Mapa/* uses Polish identifiers and short Polish comments. All player-facing text in Polish with correct diacritics and plural forms (1 rabatka / 2–4 rabatki / 5+ rabatek style).
- Save format (UnityGardenSave in NativeGarden.cs, validated by GardenSaveRepository) must stay backward compatible: new fields additive with safe defaults, JsonUtility-serializable ([Serializable], public fields), old saves must still load. Check GardenSaveRepository.Validate for any new field.
- MapaScenariusz.cs (PlayMode scenario run by Assets/Tests/PlayMode/MapaGraTests.cs on CI) and EditMode tests in Assets/Tests/EditMode/*.cs encode current behaviour. When you change behaviour, update the affected checks/tests so they assert the NEW intended behaviour (never delete a check just to make it pass; never weaken it to always-true). Also grep the *Evidence.cs scripts for assumptions you break and note them.
- Offline compile check is available and MANDATORY after your edits: run  ${HARNESS}/kompiluj.sh  — it type-checks all runtime scripts (Assets/Scripts/**) plus Assets/Tests/{PlayMode,EditMode}/*.cs against Unity reference assemblies + a uGUI stub. It must print "KOMPILACJA OK". (The stub is minimal: if an error is clearly a missing member of the uGUI/Unity6 STUB for a real Unity API, you may add that real API member to ${HARNESS}/stuby/*.cs; never add fake APIs.) Run it only from the agent that currently owns the tree; do not run builds concurrently in the same harness folder.
- Python economy simulation (port of the game rules): ${REPO}/Docs/Evidence/Zestaw-2026-10-19/audyt-logiki/ (silnik.py = rules port, symulacja.py = strategies/milestones, rentownosc.py, kamienie.py, cykl.py, katalog.py). Run with python3 from that folder.
- When done with your group, commit ONLY the files you changed (git add <paths>; never git add -A of unrelated files) with a Polish commit message: first line a short summary, blank line, a few bullet lines, then exactly these trailer lines at the end:
Co-Authored-By: Claude Opus 5.5 (1M context) <noreply@anthropic.com>
<Claude-Session line of YOUR session, if your harness gives one>

BACKGROUND (read these first)
- Logic audit with file:line evidence: Docs/Evidence/Zestaw-2026-10-19/audyt-logiki-gry.md (sections B1–B12, section 3 progression curve).
- Owner-delegated DECISIONS you must implement (do not re-decide them): Docs/Handoff/PRZEKAZANIE_2026-10-19_wieczor.md section 4 (Krok 1 and Krok 2 tables).
- Project status log: Docs/STAN_PROJEKTU.md (do not edit it; the orchestrator will).
- Economy/ownership: NativeGarden is the only owner of coins, stock and save. Map layer (Assets/Scripts/Mapa/*, MapaGra) presents and routes actions into NativeGarden.
`

const GROUPS = [
  {
    key: 'czas-podlewanie',
    title: 'Czas, królik, podlewanie i klienci',
    task: `
YOUR GROUP: clock rollback (B11), rain rabbit reward (B11), watering a mature plant (B10.1), customer counting (B11 serve).
1) Clock moved back: GardenCultivationRules.PlanAdvance currently returns 0 steps while now < lastSim, freezing the garden up to 7 days. Decision: a rollback of more than 10 minutes is treated as a clock repair (same path as the existing >7-day repairFutureClock handling: re-anchor lastSim to now without awarding growth); small rollbacks (<10 min) keep the current behaviour. Update GardenCultivationClock if the repair is applied there. Add/adjust tests or scenario checks.
2) Rain rabbit: the "Deszcz" button stays a player toggle. The guest reward window must be computed from the last claim time: reward available again only when now >= lastGuestAtMs + 2 h (store a new additive save field, e.g. lastGuestAtMs, default 0 = available; migrate from the old rainRewardWindow sensibly). Remove the fixed UTC/2h grid so 11:59 + 12:00 double claims are impossible. Keep MapaZycie's rabbit visuals working (it calls ClaimGuest).
3) Watering a mature plant: block watering when growth >= 1 (p.planted && p.growth < 1) everywhere: NativeGarden.WaterSelected/Water, HUD waterButton.interactable, MapaGra bubble logic (Rodzaj.Podlej must never be offered for a ready plant; Zbierz wins), and story Record("water") must not count for a blocked action. Give a Polish status when blocked ("Roślina jest gotowa do zbioru — zbierz ją."). Update tests (T02 tests / MapaScenariusz / Evidence) that assume watering a mature plant works, so they assert the new rule.
4) Serve: count one served customer per stall VISIT, not per transaction (NativeGarden.SellAtStall / GardenStall / MapaStragan; find where Record("serve") happens). A visit = one opening of the stall sale panel for a customer; multiple sales in the same open panel count once. Keep sell totals unchanged.
Update the Python port (silnik.py/symulacja.py) only if these rules are modelled there.
`
  },
  {
    key: 'mapa-postep',
    title: 'Płatne miejsca, prezenty i pary rabat',
    task: `
YOUR GROUP: paid places without function (B5), unplantable level gifts (B5), gap in bed pairs (B12).
1) B5: buying map places m05 "Tunel foliowy"/szklarnia-1, m08 parcela-2, m09 szklarnia-2, m12 pasieka, szklarnia-3 only writes mapUnlocks and does nothing. Decision: until they have a function, show them as "Wkrótce" with NO "Kup" (MapaStan.Wkrotce path / stopień −1), BUT keep bed-pair offers (rodzaj "para") on any of those places fully purchasable (e.g. m15 sells para-16 before szklarnia-3 — the pair must stay buyable; only the non-pair building/place offers become "Wkrótce"). Prefer doing this in runtime code based on offer kind (e.g. any offer whose rodzaj has no implemented effect → treated as Wkrótce) rather than scene edits; make sure already-bought legacy mapUnlocks in old saves don't crash or show weird states. Make the place panel text honest ("Będzie w kolejnej wersji").
   SpeciesUnlockHint for greenhouse species: "Szklarnia będzie w kolejnej wersji. Nasiona zostają w Spiżarni." (the inventory is now called "Spiżarnia" in UI — check current naming in hints).
   Level gifts (GardenProgressionRules / NativeGarden progression: gifts at levels 12, 14 are greenhouse species; 16/18/20 need Rosa/dew): when the listed gift species cannot be planted in this version (CanGrowSpecies false / not supportedGround / missing in speciesCatalog / requires something unavailable), substitute a plantable species (deterministically, e.g. the most valuable plantable unlocked species the player can grow) and announce that one. Keep save compatibility.
2) B12: pairs of beds unlock at levels 1 → 4 → 10 → 13 → 15; decision: pair "Rabaty 11–12" (para-12) available from level 7 instead of 10. The level is stored on the scene offer (MapaOgrodu.unity, around "id: para-12 ... stopien: 10") and on the place m10 "Pole kwiatów na bukiety" (stopien 10), generated from Tools data (Tools/SceneLoop/W2/Source/r8/katalog-odblokowan-r8.json and/or Tools/Mapa/*). Investigate how the number on the place sign (tabliczka) is shown: if the sign number is drawn from the place's stopien at runtime or the sign sprite set has a 7, change data consistently (scene scalar + generator source). If changing the sign is not possible without new art, implement it so the sign and the buyability agree (e.g. runtime override for that offer and the sign number) — the player must never see "10" on the sign while it is buyable at 7. Also check GardenProgressionRules / plots progression and the Kronika plot tasks for consistency, and the simulation (symulacja.py/kamienie.py model pair levels — update them and record before/after milestone timings in your final report).
Update MapaScenariusz checks (it has checks about places/offers/"Wkrótce"/pairs) to the new behaviour.
`
  },
  {
    key: 'start-sadzenie-halina',
    title: 'Gatunki startowe, Posadź z zapasu, Halina',
    task: `
YOUR GROUP: starting species (B6), "Posadź" uses owned seeds (B7), Halina request swap limit (B4).
1) B6: a NEW MAP profile currently starts with beds rose, daisy, sunflower, lavender, pansy, tulip (and the same unlockedSpecies); the tutorial "Posadź" freezes 101 of 120 coins in slow species, rose and lavender lose money. Decision: new map profile beds use fast species — the handoff says "rabaty 3–6 to tulipan, rzodkiewka, bratek, stokrotka" — interpret this against the code (figure out bed indexing on the map and the tutorial gift daisy bed) so that the starting beds the tutorial makes you plant are cheap/fast species: tulip, radish, pansy, daisy (daisy = the tutorial gift bed must stay daisy), and rose/lavender are NOT on starting beds. Make sure radish is unlocked/plantable at start (check GardenProgressionRules species unlocks and speciesCatalog). Rose and lavender stay available at the stall with a description "dobra na noc" (find where stall Kup card descriptions are built in MapaStragan / species catalog text; add a short tag for species with long growth, e.g. growth >= ~4 h → "Dobra na noc"). Apply ONLY in the map-profile start path (NativeGarden.Awake !LoadedProfile && MapaGra.Instancja, or MapaGra), NOT in the protected T02 scene data. Update the Kronika chapter 1–2 tasks only if they reference species that are no longer on starting beds.
2) B7: "Posadź" (bubble and HUD) must first plant from owned stock: if the player owns seeds of the bed's species → use them (current behaviour); else if the player owns seeds of ANOTHER plantable (CanGrowSpecies) species → change the bed's species to that one (use the existing ChangeSelectedSpecies or equivalent path so visuals/rules update) and plant it at 0 coins; only with no usable stock buy a packet of the bed's species. The bubble text/icon must show what will be planted (e.g. "Posadź rzodkiewkę" or icon of that seed packet; and the price chip only when it will actually buy). Choose deterministically when several species are owned (e.g. the one with most seeds, tie → shortest growth). Keep the existing "Brak monet · N"/"Niedostępne" states consistent with the new rule (if stock exists, there is no coin requirement). Remove/adjust the earlier hint "nasiona są w Spiżarni, posadzisz je przez Zmień" after stall purchase so it says the next empty bed will plant them.
3) B4: Halina's request swap (GardenNeighborOrders.Swap) is free and unlimited → wisdom farm. Decision: one free swap per 30 minutes, stored in neighborOrders (new additive field, e.g. lastSwapAtMs); when on cooldown the swap button is disabled/explains "Następna wymiana za N min" (find the UI that calls Swap). Points for fulfilling a request unchanged.
Update the Python port + symulacja.py strategies for B6 (new start species), B7 and B4 (swap cooldown), run symulacja.py before your change (git stash not needed: copy the folder first) and after, and include key milestone numbers before/after in your final report and in a short markdown note Docs/Evidence/Zestaw-2026-10-19/audyt-logiki/P0_2026-10-20.md (Polish).
Update MapaScenariusz checks to the new behaviour (it plays the start of a new map profile: planting, the tutorial gift, stall purchase etc.).
`
  },
]

const REPORT_SCHEMA = {
  type: 'object',
  properties: {
    commit: { type: 'string', description: 'commit sha created (or empty if none)' },
    zrobione: { type: 'array', items: { type: 'string' }, description: 'what was implemented, one line each, with file paths' },
    pominiete: { type: 'array', items: { type: 'string' }, description: 'anything not done or done differently than the decision, with reason' },
    testy: { type: 'array', items: { type: 'string' }, description: 'tests/scenario checks added or changed' },
    kompilacja: { type: 'string', description: 'last line of kompiluj.sh output' },
    symulacja: { type: 'string', description: 'before/after simulation numbers if run, else empty' },
    ryzyka: { type: 'array', items: { type: 'string' }, description: 'things that can only be verified in Unity / risks' },
  },
  required: ['commit', 'zrobione', 'pominiete', 'testy', 'kompilacja', 'ryzyka'],
}

phase('Wdrozenie')
const reports = []
for (const g of GROUPS) {
  const r = await agent(
    `${CONTEXT}\n${g.task}\n\nWork carefully: read the relevant code fully before editing, keep diffs minimal and focused, make sure kompiluj.sh prints KOMPILACJA OK, then commit your group. Earlier groups may already have committed related changes on this branch (see git log); build on them, do not revert them. Return the structured report.`,
    { label: `wdrozenie:${g.key}`, phase: 'Wdrozenie', schema: REPORT_SCHEMA }
  )
  reports.push({ group: g.title, report: r })
  log(`${g.title}: ${r ? (r.commit || 'bez commita') : 'agent nie zwrócił wyniku'}`)
}

const summary = JSON.stringify(reports, null, 1)

const FINDINGS_SCHEMA = {
  type: 'object',
  properties: {
    findings: {
      type: 'array',
      items: {
        type: 'object',
        properties: {
          severity: { type: 'string', enum: ['blocker', 'major', 'minor'] },
          file: { type: 'string' },
          line: { type: 'number' },
          problem: { type: 'string' },
          scenario: { type: 'string', description: 'concrete input/state leading to wrong behaviour' },
          fix: { type: 'string' },
        },
        required: ['severity', 'file', 'problem', 'scenario', 'fix'],
      },
    },
  },
  required: ['findings'],
}

const REVIEWS = [
  {
    key: 'unity-poprawnosc',
    prompt: `Review lens: CORRECTNESS & UNITY RUNTIME. Read the full diff (git diff origin/main...HEAD) and the surrounding code. Look for: null references in Awake/Start order, JsonUtility serialization pitfalls of new save fields (non-public, properties, dictionaries, nullable, default values on old saves, GardenSaveRepository.Validate rejecting new/old data), save backward compatibility (load an old save JSON mentally), exceptions in Update/LateUpdate, coroutine/busy-flag leaks, integer overflow, time arithmetic (ms vs s, UTC), off-by-one in bed indexing, logic that differs between NativeGarden and MapaGra for the same rule, and anything that would fail only in Unity (serialized field renamed → scene reference lost, [SerializeField] removed, MonoBehaviour field order). To type-check, copy the harness first: cp -r ~/.cache/ogrodek-kompilacja /tmp/kc-r1 && KOMPILACJA_CACHE=/tmp/kc-r1 ${HARNESS}/kompiluj.sh ${REPO}. Do NOT edit repo files.`,
  },
  {
    key: 'logika-gry',
    prompt: `Review lens: GAME LOGIC vs DECISIONS. Compare the implementation (git diff origin/main...HEAD) against Docs/Handoff/PRZEKAZANIE_2026-10-19_wieczor.md section 4 (Krok 1 + Krok 2) and the audit Docs/Evidence/Zestaw-2026-10-19/audyt-logiki-gry.md. For each decision: is it fully and correctly implemented, consistent across every entry point (map bubble, HUD buttons, stall, Kronika hint, scenario), with honest, correct Polish texts (diacritics, plurals, one name "Spiżarnia" for the inventory)? Play through a new player's first hour mentally on the map (start beds, tutorial gift daisy, planting, watering, harvest, stall sale, first pair purchase, Halina request + swap, level gifts, Kronika chapters 1–5) and report anything illogical, exploitable or dead-ended. Also check the rewritten Kronika chapters are achievable (kinds actually recorded, numbers reachable: max 16 beds, max 22 species). Do NOT edit repo files.`,
  },
  {
    key: 'testy-ekonomia',
    prompt: `Review lens: TESTS, SCENARIO & ECONOMY. (1) For every behaviour change in git diff origin/main...HEAD, find every check in Assets/Scripts/Mapa/MapaScenariusz.cs, Assets/Tests/**, and Assets/Scripts/*Evidence.cs that encodes the OLD behaviour and was not updated (would fail on CI), or new checks that are wrong/flaky/always-true. Note which evidence scripts actually run on CI (see .github/workflows/ci.yml and Assets/Tests). (2) Run the Python simulation in Docs/Evidence/Zestaw-2026-10-19/audyt-logiki (python3 symulacja.py, kamienie.py, rentownosc.py) and check that the port reflects the new rules (start species, Posadź from stock, Halina swap cooldown, para-12 at level 7, gifts substitution) and that the new curve has no dead zones > 60 min without anything new to do or buy in the first 4 hours, and no runaway exploit; report numbers. To type-check, copy the harness first: cp -r ~/.cache/ogrodek-kompilacja /tmp/kc-r3 && KOMPILACJA_CACHE=/tmp/kc-r3 ${HARNESS}/kompiluj.sh ${REPO}. Do NOT edit repo files.`,
  },
]

phase('Recenzja')
const reviews = await parallel(REVIEWS.map(rv => () =>
  agent(`${CONTEXT}\n\nYou are an independent reviewer of the changes just made on this branch. Implementation reports:\n${summary}\n\n${rv.prompt}\n\nReport only real problems with a concrete failure scenario; no style nits. Return the structured findings (empty list if none).`,
    { label: `recenzja:${rv.key}`, phase: 'Recenzja', schema: FINDINGS_SCHEMA })
    .then(res => ({ lens: rv.key, findings: res ? res.findings : [] }))
))

const allFindings = reviews.filter(Boolean).flatMap(r => r.findings.map(f => ({ ...f, lens: r.lens })))
log(`Uwagi recenzentów: ${allFindings.length} (blocker: ${allFindings.filter(f => f.severity === 'blocker').length}, major: ${allFindings.filter(f => f.severity === 'major').length})`)

phase('Poprawki')
let fixReport = null
if (allFindings.length) {
  fixReport = await agent(
    `${CONTEXT}\n\nIndependent reviewers reported these findings on the branch's changes:\n${JSON.stringify(allFindings, null, 1)}\n\nFor EACH finding: first verify it against the actual code (reviewers can be wrong — reproduce the reasoning, check the scenario). If it is real and in scope, fix it minimally; if not real, say why. Blockers and majors must be resolved or explicitly justified. Then run ${HARNESS}/kompiluj.sh until KOMPILACJA OK, re-run the simulation if economy code changed, and commit the fixes (one commit, Polish message, trailers as specified). Return the structured report; in 'zrobione' list each finding as 'NAPRAWIONE: ...' or 'ODRZUCONE: ... (powód)'.`,
    { label: 'poprawki', phase: 'Poprawki', schema: REPORT_SCHEMA }
  )
}

return { reports, findings: allFindings, fixReport }
