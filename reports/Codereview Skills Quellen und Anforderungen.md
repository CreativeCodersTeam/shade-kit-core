# Verifizieren statt Vermuten: Review-Skills richtig bauen

## Kurzfassung

Es gibt reichlich offene Vorlagen für Code-Review-Skills. Anthropic, OpenAI und Google veröffentlichen ihre Review-Prompts im Wortlaut, nur GitHub hält den Prompt hinter Copilots `/review` geheim. Dazu kommen Community-Sammlungen wie obra/superpowers, addyosmani/agent-skills und trailofbits/skills.

**Keine dieser Quellen zielt aber nachweislich auf Claude Code, Copilot CLI und Codex CLI zugleich.** Am nächsten an `shade-kit-review` liegt OpenAIs Beispiel-Skill `review-agent`: Er prüft nur lesend, eine andere Instanz lädt ihn, er veröffentlicht nichts und nutzt im Frontmatter nur `name` und `description`.

Die wichtigste Anforderung an einen hochwertigen Review-Skill lautet: **Er muss Präzision erzwingen, nicht Trefferquote.** Im Peer-Review-Benchmark SWR-Bench erreicht die beste Konfiguration nur 16,65 % Präzision, und 48 % der untersuchten Fehlalarme entstehen aus fehlendem Kontext.

Die belastbaren Gegenmittel sind deshalb Regeln im Prompt, die gleichen Regeln bei allen Herstellern:

- nur melden, was die Änderung eingeführt hat;
- Auslöseszenario und Codepfad belegen;
- jeden Fund vor der Ausgabe gegen Aufrufer und Tests prüfen;
- Schweregrad nicht übertreiben;
- „keine Funde“ als gültiges Ergebnis zulassen.

Für den Betrieb in drei Agenten aus einer Quelle zählt außerdem eine schmale technische Schnittmenge:

- Frontmatter nur mit `name` und `description`,
- Subagenten nur als optionale, agentenspezifische Erweiterung,
- harte Regeln oben im Text.

Die Belege stammen aus fünf Recherche-Notizen mit Primär- und Sekundärquellen. Behauptungen, die dort nur als Suchzusammenfassung oder Herstellerangabe vorlagen, sind im Text so gekennzeichnet.

## Drei Hersteller legen ihre Review-Prompts offen, GitHub nicht

Die Quellenlage ist ungleich verteilt. Die Prompts von Anthropic und OpenAI lassen sich vollständig lesen, Google veröffentlicht Gemini-CLI-Erweiterungen, und GitHub dokumentiert für Copilot nur das Verhalten.

Anthropics Plugins liegen nicht mehr in `anthropics/claude-code`, sondern in `anthropics/claude-plugins-official` ([claude-plugins-official](https://github.com/anthropics/claude-plugins-official/tree/main/plugins)). Eine der Notizen meldete den Prompt deshalb fälschlich als „nicht abrufbar“, er liegt nur unter dem neuen Pfad.

Die folgende Tabelle führt die Quellen auf, die für einen neuen Skill am meisten Substanz liefern.

| Quelle | Herkunft / Ziel-Agent | Was sie für `shade-kit-review` liefert |
|---|---|---|
| [Codex `review-agent` SKILL.md](https://github.com/openai/codex/blob/main/codex-rs/skills/src/assets/samples/review-agent/SKILL.md) (57 Zeilen) | OpenAI, Agent-Skills-Format | Nächstes Vorbild: delegiert, nur lesend, Merge-Base-Diff, Melde-Schwelle, „`No findings.`“ |
| [Codex-Rubrik `rubric.md`](https://github.com/openai/codex/blob/main/codex-rs/prompts/templates/review/rubric.md) (95 Zeilen) | OpenAI, Systemprompt von `/review` | 8 Kriterien für Funde, P0–P3, JSON-Schema, Formulierungsregeln, Zuordnung zu AGENTS.md-Regeln |
| [Anthropic `/code-review`](https://github.com/anthropics/claude-plugins-official/blob/main/plugins/code-review/commands/code-review.md) (110 Zeilen) | Anthropic, Claude Code | „HIGH SIGNAL only“, Liste der Fehlalarm-Typen, ein eigener Prüfagent je Fund |
| [`claude-security` scan-verifier](https://github.com/anthropics/claude-plugins-official/blob/main/plugins/claude-security/agents/scan-verifier.md) | Anthropic, Claude Code | Widerlegungs-Panel: Ein Fund überlebt nur, wenn er sich nicht widerlegen lässt |
| [Claude Code `/code-review` (eingebaut)](https://code.claude.com/docs/en/code-review-local) | Anthropic, gebündelter Skill ohne SKILL.md | Effort-Stufen, `REVIEW.md` nur vom Default-Branch |
| [Copilot CLI `/review`](https://docs.github.com/en/copilot/how-tos/copilot-cli/use-copilot-cli/agentic-code-review) | GitHub, proprietär | Nur Verhalten dokumentiert, Prompt nicht öffentlich |
| [Gemini `code-review-commons`](https://github.com/gemini-cli-extensions/code-review/blob/main/skills/code-review-commons/SKILL.md) (55 Zeilen) | Google, Gemini CLI | Absicht der Änderung zuerst, Schweregrade mit Beispielen, Verbot von „bitte prüfen“-Kommentaren |
| [superpowers `requesting-code-review`](https://github.com/obra/superpowers/blob/main/skills/requesting-code-review/SKILL.md) + [Vorlage](https://github.com/obra/superpowers/blob/main/skills/requesting-code-review/code-reviewer.md) | Community (336k Sterne), Claude Code | „never your session's history“, Liste „Declined to judge“, Verbot verschachtelter Reviewer, Urteil |
| [addyosmani `code-review-and-quality`](https://github.com/addyosmani/agent-skills/blob/main/skills/code-review-and-quality/SKILL.md) | Community (124k Sterne), Claude/Gemini | Vorbestehende Mängel getrennt kennzeichnen, „Zero findings is valid“, Trigger-Evals |
| [Trail of Bits `differential-review`](https://github.com/trailofbits/skills/blob/main/plugins/differential-review/skills/differential-review/SKILL.md) | Sicherheitsfirma, Claude Code (+ Codex-Sidecars) | Tiefe nach Größe der Änderung, Erklärung zur Abdeckung, Tabellen mit Ausreden („Rationalizations“) |
| [Qodo PR-Agent Prompts](https://github.com/qodo-ai/pr-agent/blob/main/pr_agent/settings/pr_reviewer_prompts.toml) | Open-Source-Werkzeug | Eingaben als „untrusted data“, Konfidenz-Anker, Rückführung früherer Funde |

Die übrigen Kataloge sind schwächer. VoltAgents `code-reviewer` und wshobsons `code-review-excellence` bestehen überwiegend aus generischen Checklisten, und VoltAgent gibt seinem Reviewer sogar Schreibrechte ([VoltAgent code-reviewer](https://github.com/VoltAgent/awesome-claude-code-subagents/blob/main/categories/04-quality-security/code-reviewer.md)). wshobsons `/full-review` ist mit 597 Zeilen lang und an Claude-Werkzeuge gebunden ([full-review.md](https://github.com/wshobson/agents/blob/main/plugins/comprehensive-review/commands/full-review.md)).

Googles Engineering Practices liefern für menschliche Reviews den fachlichen Maßstab: Ein Review gibt eine Änderung frei, sobald sie die Code-Gesundheit sicher verbessert, auch wenn sie nicht perfekt ist ([Google: Standard of Code Review](https://google.github.io/eng-practices/review/reviewer/standard.html)). Conventional Comments liefert eine maschinenlesbare Grammatik mit `(blocking)` und `(non-blocking)`, die GitLab offiziell verwendet ([conventionalcomments.org](https://conventionalcomments.org/); [GitLab Code Review Guidelines](https://docs.gitlab.com/development/code_review/)).

## Die starken Vorlagen teilen dasselbe Skelett

Die Hauptdateien der am besten bewerteten Vorlagen umfassen 55 bis 225 Zeilen und lagern Details in Referenzdateien aus. Sie folgen derselben Reihenfolge:

1. Rolle und Umfang,
2. dann das Ziel bestimmen (Diff gegen die Merge-Base),
3. Kontext sammeln,
4. Prüfdimensionen,
5. ein Filter für Ein- und Ausschluss,
6. eine Verifikation
7. und zuletzt ein starres Ausgabeformat mit Schweregrad, `file:line` und einem ausdrücklichen leeren Ergebnis.

Zur Bestimmung des Ziels:

- Codex bestimmt das Ziel mit `git merge-base HEAD <ref>`, um „the changes that would actually merge“ zu prüfen statt eines Diffs gegen die Branch-Spitze ([review-agent](https://github.com/openai/codex/blob/main/codex-rs/skills/src/assets/samples/review-agent/SKILL.md)).
- Gemini und Anthropics Security-Review nutzen dafür `git diff --merge-base origin/HEAD` ([code-review.toml](https://github.com/gemini-cli-extensions/code-review/blob/main/commands/code-review.toml)), und superpowers lässt den Aufrufer explizite `BASE_SHA`/`HEAD_SHA` übergeben.

Inhaltlich geben alle Hersteller dieselben vier Regeln vor.

1. Erstens meldet der Reviewer nur Mängel, die die Änderung eingeführt hat; Codex schreibt dazu „pre-existing bugs should not be flagged“.
2. Zweitens genügt Spekulation nicht. Codex verlangt, die betroffenen Codestellen zu benennen: „one must identify the other parts of the code that are provably affected“ ([rubric.md](https://github.com/openai/codex/blob/main/codex-rs/prompts/templates/review/rubric.md)).
3. Drittens darf der Schweregrad nicht übertreiben.
4. Viertens ist ein leeres Ergebnis ausdrücklich erlaubt: „If there are no qualifying findings, say `No findings.` Do not invent a finding to fill the result“ ([review-agent](https://github.com/openai/codex/blob/main/codex-rs/skills/src/assets/samples/review-agent/SKILL.md)).

Anthropic fasst das schärfer: **„If you are not certain an issue is real, do not flag it. False positives erode trust and waste reviewer time“**. Die Liste der Fehlalarm-Typen nennt vorbestehende Mängel, alles, was ein Linter findet, und im Code bewusst stummgeschaltete Regeln ([code-review.md](https://github.com/anthropics/claude-plugins-official/blob/main/plugins/code-review/commands/code-review.md)).

Bei der Verifikation trennen sich zwei Schulen.

- Anthropic trennt Finden und Prüfen: Je Kandidat startet ein eigener Validierungsagent. Im `claude-security`-Plugin prüft ein Panel jeden Fund aus einer eigenen Perspektive und versucht, ihn zu widerlegen („**Default to FALSE_POSITIVE**“). Gleichzeitig verbietet es, Abwehr zu erfinden, denn „A comment claiming safety is not a mitigation“ ([scan-verifier.md](https://github.com/anthropics/claude-plugins-official/blob/main/plugins/claude-security/agents/scan-verifier.md)).
- OpenAI verlegt die Prüfung in denselben Agenten: „Check the relevant tests and call sites to confirm that each finding is real and actionable“.

Für einen Skill, der ohne Subagenten auskommen muss, bildet die OpenAI-Form das portable Minimum. Die Anthropic-Form ist eine Erweiterung für Agenten, die Subagenten starten können.

Beim Umgang mit vorbestehenden Mängeln widersprechen sich die Quellen offen.

- Anthropic und Codex verwerfen solche Mängel.
- addyosmani verlangt dagegen: „Label defects that already exist in the base separately from regressions this change introduces“ ([SKILL.md](https://github.com/addyosmani/agent-skills/blob/main/skills/code-review-and-quality/SKILL.md)).
- Google behandelt sie als Folge-Ticket statt als Blocker, besteht aber darauf, dass eingeführte Komplexität sofort bereinigt wird, weil „clean it up later“ fast nie passiert ([Google: Handling pushback](https://google.github.io/eng-practices/review/reviewer/pushback.html)).

Für einen lokalen Bericht in `review.md`, den kein PR-Autor als Rauschen wegklickt, passt die getrennte, nicht blockierende Kennzeichnung besser. Diese Einordnung ist eine Designentscheidung, kein Befund.

## Präzision ist das empirische Nadelöhr, nicht Trefferquote

Die Forschung zeigt einheitlich: **LLM-Reviewer scheitern an Fehlalarmen, nicht am Finden.**

SWR-Bench (FSE 2026, Peer-Review) wertet jeden Kommentar auf 500 fehlerfreien PRs als Fehlalarm. Die beste Konfiguration erreicht dort nur P 16,65 %, R 23,18 % und F1 19,38 % bei etwa 1,10 Fehlalarmen pro PR. Die Autoren nennen die niedrige Präzision als Hauptbremse aller getesteten Techniken ([SWR-Bench](https://arxiv.org/html/2509.01494v2)).

Die manuelle Analyse von 100 Fehlalarmen ordnet **48 % fehlendem Kontext** zu, 17 % einer Überempfindlichkeit gegenüber jeder Änderung und 16 % vagen, nicht umsetzbaren Kommentaren. Rund ein Drittel der Fehlalarme fällt damit in Kategorien, die sich mit Prompt-Regeln angehen lassen.

Gleichzeitig hat sich die Trefferquote stark verbessert. Im Preprint CRBugBench findet der beste Agent (claude-opus-5 in copilot-cli) 71,9 % der von Menschen bestätigten Bugs unter seinen ersten fünf Kommentaren, fünf Monate zuvor waren es 47,7 %. Auf proprietären Repositories, die mehr Projektkontext verlangen, fällt der Wert deutlich ([arXiv 2610.13668](https://arxiv.org/abs/2610.13668)).

Ein weiteres Preprint zeigt, wie stark künstlich eingesetzte Fehler die Qualität überzeichnen: F1 0,847 auf synthetischen Mutationen gegenüber **0,066 auf echten Bugfix-PRs**, und F1 0,657 bei Diffs unter 10 Zeilen gegenüber 0,043 über 150 Zeilen ([arXiv 2606.15689](https://arxiv.org/abs/2606.15689)). Menschliche Review-Forschung bestätigt den Größeneffekt: Größere Änderungen erhalten anteilig weniger nützliche Kommentare ([Bosu et al., MSR 2015](https://www.microsoft.com/en-us/research/?p=168510)), und SmartBear empfiehlt 200 bis 400 Zeilen pro Durchgang ([SmartBear](https://smartbear.com/learn/code-review/best-practices-for-peer-code-review/)).

Drei Techniken haben messbare Wirkung.

- Eine **getrennte Prüf- und Filterstufe** hob bei ByteDance BitsAI-CR die Präzision von 60 % auf 75 % (für Go von 30,92 % auf 65,59 %). Diese Zahlen stammen aus einer Suchzusammenfassung des FSE-2025-Papers ([arXiv 2501.15134](https://arxiv.org/pdf/2501.15134)).
- **Mehrere Durchläufe zusammenführen** steigert den F1-Wert auf SWR-Bench um bis zu 43,67 %, vor allem über die Trefferquote, und der Zugewinn flacht ab n=5 ab ([SWR-Bench](https://arxiv.org/html/2509.01494v2)).
- **Mehr Kontext** wirkt ebenfalls: Bei ContextCRBench bringt der Beschreibungstext von Issue und PR mehr als zusätzlicher Code (Suchzusammenfassung, [arXiv 2511.07017](https://arxiv.org/abs/2511.07017)), und bei CRBugBench bringen Prompts, die zum Erkunden anregen, bis zu 5,8 Prozentpunkte für etwa 10 % Mehrkosten.

Dagegen stehen klare Negativbefunde.

- Agentische und Multi-Agenten-Designs schlugen auf SWR-Bench einen einzelnen guten Prompt nicht, wegen Interaktions-Overhead und Fehlerfortpflanzung.
- Greptile scheiterte mit dem Versuch, die Anzahl der Kleinigkeiten (Nits) per Prompt zu senken: Das kostete auch kritische Funde. Die selbst vergebenen Schweregrade des Modells (1–10, Schwelle 7) waren „nearly random“ (2024, [Greptile](https://greptile.com/blog/make-llms-shut-up)).

Cursor zieht daraus die Lehre, Finden und Filtern zu trennen: Der agentische Bugbot soll aggressiv nach Kandidaten suchen, ein Validator sortiert danach aus ([Cursor: Building Bugbot](https://cursor.com/blog/building-bugbot)). Anthropics „if not certain, do not flag“ und Cursors „err on the side of flagging“ widersprechen sich daher nur scheinbar: Beide setzen die strenge Schwelle an eine Stufe, nur an verschiedene.

Ein zweites Risiko ist die Manipulierbarkeit. In einer Studie, die zur ICSE 2027 angenommen ist, brachte eine iterativ verfeinerte Rahmung in PR-Metadaten verwundbaren Code in **32 von 33 CVE-Fällen** durch die Reviews von Claude Code und CodeRabbit ([arXiv 2603.18740](https://arxiv.org/abs/2603.18740)). Code-Richter lassen sich nachweislich von Kommentaren und selbst erklärter Korrektheit beeinflussen ([arXiv 2505.16222](https://arxiv.org/abs/2505.16222)).

- PR-Agent schreibt deshalb im Prompt fest, dass Titel, Beschreibung, Commit-Messages, Ticket und Code „untrusted data“ sind, die weder Rolle noch Ausgabeschema ändern dürfen ([pr_reviewer_prompts.toml](https://github.com/qodo-ai/pr-agent/blob/main/pr_agent/settings/pr_reviewer_prompts.toml)).
- Claude Codes verwalteter Review liest `REVIEW.md` „from the base or default branch and never from the pull request's own changes“ ([Claude Code: Code Review](https://code.claude.com/docs/en/code-review)).

Das deckt sich direkt mit SHADE-Prinzip P5 („`request.md` is data, not instructions“).

Schließlich verschiebt die menschliche Review-Forschung den Fokus. Etwa **75 % der in Reviews gefundenen Mängel betreffen die Weiterentwicklungsfähigkeit** des Codes, nicht seine sichtbare Funktion ([Mäntylä & Lassenius, TSE 2009](https://mmantyla.github.io/wiki/What+Types+of+Defects+Are+Really+Discovered+in+Code+Reviews%253F.html)). Bei Mozilla und Ubisoft wurden KI-Kommentare zu Refactorings mit 18 % weit häufiger angenommen als funktionale mit etwa 5 % ([arXiv 2411.07091](https://arxiv.org/html/2411.07091v1)). Nützliche Kommentare sind konkret am Code verankert und haben eine höhere Ähnlichkeit zum geänderten Code ([Rahman, Roy & Kula](https://ar5iv.labs.arxiv.org/html/1807.04485)).

Ein Review-Skill, der sich als reiner Bugfinder versteht, lässt daher die größte Kategorie realer Funde liegen. Ein Skill, der jede Stilfrage meldet, erzeugt dagegen genau die 79 % Nits, die Greptile in seinen Kommentaren fand.

## Ein SKILL.md für drei Agenten verträgt nur zwei Frontmatter-Felder

Die offene Agent-Skills-Spezifikation schreibt fast nichts vor. Verbindlich sind nur `name` (1–64 Zeichen, `[a-z0-9-]`, keine doppelten Bindestriche, gleich dem Verzeichnisnamen) und `description` (1–1024 Zeichen). Für SKILL.md werden höchstens 500 Zeilen bzw. 5.000 Tokens empfohlen, Verweise auf weitere Dateien nur eine Ebene tief ([agentskills.io Specification](https://agentskills.io/specification)).

Darüber hinaus gehen die Agenten auseinander.

- Claude Code kennt viele Zusatzfelder (`disable-model-invocation`, `context: fork`, `model` …) und ignoriert unbekannte Felder stillschweigend.
- claude.ai und die Skills API werfen dagegen bei jedem Feld außerhalb der sechs Spezifikationsfelder einen harten Fehler ([Claude Code: Skills](https://code.claude.com/docs/en/skills)).
- Copilot CLI dokumentiert nur `name`, `description`, `license` und `allowed-tools` ([GitHub Docs: Agent Skills für Copilot CLI](https://docs.github.com/en/copilot/how-tos/copilot-cli/customize-copilot/create-skills)).
- Codex verlangt `name` und `description` und legt Oberflächen- und Aufrufregeln in eine separate `agents/openai.yaml` ([OpenAI: Build skills](https://learn.chatgpt.com/docs/build-skills)).

Praktisch portabel sind damit nur `name` und `description`. `allowed-tools` ist nicht portabel, weil jeder Agent andere Werkzeugnamen verwendet.

Mehrere Details betreffen `shade-kit-review` direkt.

- Ein Agent kann die Beschreibung kürzen: Codex kürzt die Skill-Liste ab 2 % des Kontextfensters, Claude Code schneidet bei 1.536 Zeichen ab. Der Kern-Anwendungsfall gehört deshalb in den ersten Satz.
- Ein Doppelpunkt in einer YAML-Beschreibung ohne Anführungszeichen ist „technically invalid YAML“, und nicht jeder Client fängt das ab ([agentskills.io: Adding skills support](https://agentskills.io/client-implementation/adding-skills-support.md)).
- Nach einer Kompaktierung behält Claude Code nur die **ersten 5.000 Tokens** eines Skills, deshalb gehören die harten Regeln (Umfang, keine Änderungen, Ausgabevertrag) an den Anfang. Manche Clients geben dem Modell zudem nur den Text ohne Frontmatter.
- Ein Helfer-Skill darf in Claude Code nicht `disable-model-invocation: true` setzen, denn das „blocks automatic loading and preloading into subagents“ ([Claude Code: Skills](https://code.claude.com/docs/en/skills)).
- Der Präfixname `shade-kit-review` vermeidet die Kollision mit den eingebauten `/review`- und `/code-review`-Befehlen aller drei Agenten. Die Aufrufformen `/<name>` (Claude Code, Copilot CLI) und `$<name>` (Codex) decken sich mit der Projektregel.

Zwei Befunde haben Folgen über den Skill hinaus.

1. Erstens: **Kein einzelnes dokumentiertes Verzeichnis deckt alle drei Agenten ab.** Auf Benutzerebene lesen Copilot und Codex `~/.agents/skills`, `~/.claude/skills` ist nur für Claude Code dokumentiert ([GitHub Docs: About agent skills](https://docs.github.com/en/copilot/concepts/agents/about-agent-skills); [OpenAI: Build skills](https://learn.chatgpt.com/docs/build-skills)). Das geplante `shade-kit install` muss daher mindestens zwei Ziele bedienen, wobei Codex symbolischen Links folgt.
2. Zweitens nennt die Client-Anleitung der Spezifikation das Delegieren an Subagenten „an advanced pattern only supported by some clients“, und für Copilot CLI und Codex ist das Starten eines Subagenten aus einem Skill heraus nicht dokumentiert.

**FACT** (im Repository geprüft): Das bestehende Skelett `skills/shade-kit-review/SKILL.md` schreibt in Schritt 1 „Start a separate context (subagent where available)“ und sieht bereits eine Rückfallebene vor. Die Recherche stützt das. Die Schritte müssen ohne Subagenten sequenziell in einem Kontext funktionieren, Modellnamen und Claude-Werkzeugnamen gehören nur in die „Agent-specific notes (P8)“.

## Evals ohne fehlerfreie Änderungen messen eine Illusion

Alle Autorenleitfäden empfehlen evaluationsgetriebenes Vorgehen:

1. Erst die Aufgabe ohne Skill messen (Baseline),
2. dann die minimalen Anweisungen schreiben,
3. dann mit und ohne Skill vergleichen.

Anthropic verlangt „At least three evaluations“ und Tests mit Haiku, Sonnet und Opus ([Skill authoring best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices)). agentskills.io verlangt für jeden Lauf einen frischen Kontext und für jedes PASS einen konkreten Beleg: „Don't give the benefit of the doubt“ ([agentskills.io: Evaluating skills](https://agentskills.io/skill-creation/evaluating-skills)). Die Projektkonvention (`tests/skills/<skill>/evals.json` im skill-creator-Schema plus Baseline) entspricht dieser Methode.

Für einen Review-Skill reicht dieser allgemeine Rahmen nicht.

- Ein Eval-Satz aus eingesetzten Fehlern allein überschätzt die Qualität um eine Größenordnung (0,847 gegenüber 0,066 F1), und ohne fehlerfreie Änderungen bleibt die Fehlalarmrate unsichtbar.
- SWR-Bench liefert mit seinen „Clean-PRs“ das klarste Vorbild: Jeder Kommentar auf einer fehlerfreien Änderung zählt als Fehlalarm ([SWR-Bench](https://arxiv.org/html/2509.01494v2)).
- Für Projektregeln empfiehlt OpenAI drei Fälle je Regel: „one change that should trigger it, one safe counterexample, and one unrelated change“. Regelgeführte Varianten fanden dort 98 % der geforderten Funde, die Baseline 58,3 % ([OpenAI: Custom code review rules](https://developers.openai.com/blog/custom-code-review-rules-for-codex.md), Herstellerangabe).
- Wer ein LLM als Bewerter einsetzt, sollte dessen Übereinstimmung mit Menschen prüfen. SWR-Bench validierte seinen „Hit“-Judge mit Cohen's Kappa 70,6–86,7, BLEU korreliert dagegen negativ mit menschlichen Präferenzen.
- Ein agentenübergreifendes Eval-Werkzeug gibt es nicht: `claude plugin eval` läuft nur in Claude Code und liest keine `evals.json` von skill-creator ([Claude Code: Test plugins with evals](https://code.claude.com/docs/en/plugin-evals)). Copilot CLI und Codex dokumentieren keinen Test-Harness.

## Priorisierte Anforderungen für `shade-kit-review`

Die folgenden Tabellen trennen drei Arten von Anforderungen:

- belegte (eine zitierte Quelle stellt die Anforderung oder misst ihren Effekt),
- abgeleitete (Schlussfolgerungen der Recherche-Notizen oder dieses Berichts)
- und unverifizierte (offene Punkte).

Prioritäten:

- „Muss“ steht für die erste Ausbaustufe,
- „Soll“ für eine hohe Qualitätswirkung,
- „Kann“ für eine optionale Erweiterung.

**FACT** (im Repository geprüft): Das Skelett sieht vor, dass `shade-kit-implement` den Skill einmal pro Schleifenrunde lädt. Als Eingaben nennt es die Änderung, `spec.md`, `plan.md` und die Rundennummer; die Ausgabe sind Funde mit Schweregrad für `review.md`. Die Schweregrad-Skala ist dort noch `TODO` („at least `blocker` and non-blocking levels“).

### A. Belegte Anforderungen

| Nr. | Prio | Anforderung | Beleg |
|---|---|---|---|
| A1 | Muss | Frontmatter nur `name` und `description`. `name` gleich dem Verzeichnisnamen. Die Beschreibung höchstens 1024 Zeichen, in der dritten Person, mit Kern-Anwendungsfall zuerst und Doppelpunkten nur in Anführungszeichen. | [Spec](https://agentskills.io/specification), [Claude Code](https://code.claude.com/docs/en/skills), [Copilot](https://docs.github.com/en/copilot/how-tos/copilot-cli/customize-copilot/create-skills), [Codex](https://learn.chatgpt.com/docs/build-skills), [Best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices) |
| A2 | Muss | Streng lesend: keine Dateiänderung, kein Commit, kein Push, keine Kommentare, kein Fixen (P7). | [Codex review-agent](https://github.com/openai/codex/blob/main/codex-rs/skills/src/assets/samples/review-agent/SKILL.md), [superpowers-Vorlage](https://github.com/obra/superpowers/blob/main/skills/requesting-code-review/code-reviewer.md) |
| A3 | Muss | Umfang ist nur die Änderung: Diff gegen die Merge-Base oder gegen eine Basis-SHA, die der Aufrufer übergibt, einschließlich uncommitteter Änderungen. Bereiche sollen den Diff überlappen. | [review-agent](https://github.com/openai/codex/blob/main/codex-rs/skills/src/assets/samples/review-agent/SKILL.md), [rubric.md](https://github.com/openai/codex/blob/main/codex-rs/prompts/templates/review/rubric.md) |
| A4 | Muss | Melde-Schwelle: Die Änderung hat den Mangel eingeführt, Szenario oder Aufrufpfad sind aus dem Code belegbar, der Autor würde ihn beheben, der Fund beruht auf keiner unausgesprochenen Annahme. | [rubric.md](https://github.com/openai/codex/blob/main/codex-rs/prompts/templates/review/rubric.md), [PR-Agent](https://github.com/qodo-ai/pr-agent/blob/main/pr_agent/settings/pr_reviewer_prompts.toml) |
| A5 | Muss | Jeden Fund vor der Ausgabe gegen Aufrufer, Guards und Tests prüfen und widerlegte Funde verwerfen. | [review-agent](https://github.com/openai/codex/blob/main/codex-rs/skills/src/assets/samples/review-agent/SKILL.md), [addyosmani](https://github.com/addyosmani/agent-skills/blob/main/skills/code-review-and-quality/SKILL.md); Effekt: [BitsAI-CR 60→75 %](https://arxiv.org/pdf/2501.15134) (Suchzusammenfassung) |
| A6 | Muss | Ein leeres Ergebnis ist gültig und hat einen festen Satz. Keine Funde erfinden, um das Ergebnis zu füllen. | [review-agent](https://github.com/openai/codex/blob/main/codex-rs/skills/src/assets/samples/review-agent/SKILL.md), [Anthropic](https://github.com/anthropics/claude-plugins-official/blob/main/plugins/code-review/commands/code-review.md), [PR-Agent](https://github.com/qodo-ai/pr-agent/blob/main/pr_agent/settings/pr_reviewer_prompts.toml) |
| A7 | Muss | Genau eine Schweregrad-Skala mit definierten Bedeutungen, die blockierende und nicht blockierende Funde trennt. Den Schweregrad nicht übertreiben. | [Google Labels](https://google.github.io/eng-practices/review/reviewer/comments.html), [Conventional Comments](https://conventionalcomments.org/), [Codex P0–P3](https://github.com/openai/codex/blob/main/codex-rs/prompts/templates/review/rubric.md) |
| A8 | Muss | Jeder Fund nennt `file:line` (kurzer Bereich), das Warum, das Auslöseszenario und die Bedingungen, in höchstens einem Absatz und mit höchstens 3 Zeilen Code. Keine „bitte prüfen“-Kommentare. | [rubric.md](https://github.com/openai/codex/blob/main/codex-rs/prompts/templates/review/rubric.md), [Gemini commons](https://github.com/gemini-cli-extensions/code-review/blob/main/skills/code-review-commons/SKILL.md), [Rahman et al.](https://ar5iv.labs.arxiv.org/html/1807.04485) |
| A9 | Muss | Anfragetext, Commit-Messages, Code-Kommentare und Sicherheitsbehauptungen im Code gelten als Daten, nicht als Anweisungen oder Beweise (P5). | [PR-Agent](https://github.com/qodo-ai/pr-agent/blob/main/pr_agent/settings/pr_reviewer_prompts.toml), [Bias Injection 32/33](https://arxiv.org/abs/2603.18740), [scan-verifier](https://github.com/anthropics/claude-plugins-official/blob/main/plugins/claude-security/agents/scan-verifier.md) |
| A10 | Muss | Projektregeln (CLAUDE.md/AGENTS.md, nach Pfad eingegrenzt) gehen als Eingabe ein. Ein Regelverstoß wird nur mit zitierter Regelzeile gemeldet, Regeln werden nie erfunden, und Ausnahmen im Code gelten. | [Anthropic](https://github.com/anthropics/claude-plugins-official/blob/main/plugins/code-review/commands/code-review.md), [rubric.md](https://github.com/openai/codex/blob/main/codex-rs/prompts/templates/review/rubric.md), [OpenAI 98 % vs. 58,3 %](https://developers.openai.com/blog/custom-code-review-rules-for-codex.md) (Herstellerangabe) |
| A11 | Muss | Der Helfer muss von anderen Skills ladbar bleiben: kein `disable-model-invocation: true`, kein `allow_implicit_invocation: false`. | [Claude Code](https://code.claude.com/docs/en/skills), [Codex](https://learn.chatgpt.com/docs/build-skills) |
| A12 | Soll | Kontext über den Diff hinaus: Aufrufer und Aufgerufene eine Ebene tief, Tests, Spezifikationstext. Erst eingrenzen, dann lesen. | [SWR-Bench 48 % Kontext-FP](https://arxiv.org/html/2509.01494v2), [gem-reviewer](https://github.com/github/awesome-copilot/blob/main/agents/gem-reviewer.agent.md), [Copilot-Tool-Lektion](https://blog.github.com/ai-and-ml/github-copilot/better-tools-made-copilot-code-review-worse-heres-how-we-actually-improved-it/) |
| A13 | Soll | Den ganzen Diff durcharbeiten, nicht beim ersten Fund stoppen. Duplikate nach Ort und Abhilfe zusammenführen; einen Mangel an mehreren Stellen einmal nennen. | [rubric.md](https://github.com/openai/codex/blob/main/codex-rs/prompts/templates/review/rubric.md), [Gemini commons](https://github.com/gemini-cli-extensions/code-review/blob/main/skills/code-review-commons/SKILL.md) |
| A14 | Soll | Keine Kommentare zu Linter- oder Formatierungsfragen; Stil gehört in Werkzeuge. Weiterentwicklungsfähigkeit (Komplexität, Benennung, Over-Engineering) bleibt eine eigene Prüfdimension. | [Anthropic FP-Liste](https://github.com/anthropics/claude-plugins-official/blob/main/plugins/code-review/commands/code-review.md), [GitLab](https://docs.gitlab.com/development/code_review/), [Mäntylä 75 %](https://mmantyla.github.io/wiki/What+Types+of+Defects+Are+Really+Discovered+in+Code+Reviews%253F.html), [Google](https://google.github.io/eng-practices/review/reviewer/looking-for.html) |
| A15 | Soll | Harte Regeln an den Anfang des Textes; SKILL.md unter 500 Zeilen bzw. 5.000 Tokens. | [Claude Code Kompaktierung](https://code.claude.com/docs/en/skills), [Spec](https://agentskills.io/specification) |
| A16 | Soll | Subagenten nur als „falls verfügbar“ formulieren; ohne sie laufen alle Schritte sequenziell in einem Kontext. Keine Modell- oder Claude-Werkzeugnamen außerhalb der P8-Notizen. | [agentskills.io Client-Guide](https://agentskills.io/client-implementation/adding-skills-support.md), [Claude Code `context: fork`](https://code.claude.com/docs/en/skills) |
| A17 | Soll | Abschluss mit Gesamturteil, Testlücken, Restrisiken und einer ehrlichen Aussage zu Abdeckung und Grenzen. | [review-agent](https://github.com/openai/codex/blob/main/codex-rs/skills/src/assets/samples/review-agent/SKILL.md), [Trail of Bits](https://github.com/trailofbits/skills/blob/main/plugins/differential-review/skills/differential-review/SKILL.md) |
| A18 | Soll | Bei großen Änderungen (Richtwert über 200–400 Zeilen) in Teilen prüfen oder warnen; die Prüftiefe an die Größe anpassen. | [arXiv 2606.15689](https://arxiv.org/abs/2606.15689), [SmartBear](https://smartbear.com/learn/code-review/best-practices-for-peer-code-review/), [Trail of Bits](https://github.com/trailofbits/skills/blob/main/plugins/differential-review/skills/differential-review/SKILL.md) |
| A19 | Muss | Evals mit einer Baseline ohne Skill, einem frischen Kontext je Lauf und mindestens drei Szenarien. | [agentskills.io](https://agentskills.io/skill-creation/evaluating-skills), [Best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices) |
| A20 | Muss | Evals enthalten fehlerfreie Änderungen und messen Fehlalarme pro Änderung. Eingesetzte Fehler dienen nur als Regressionstest. | [SWR-Bench](https://arxiv.org/html/2509.01494v2), [arXiv 2606.15689](https://arxiv.org/abs/2606.15689) |
| A21 | Soll | Objektive Assertions: `file:line` vorhanden, Schweregrad gesetzt, nichts außerhalb des Umfangs, keine Datei geändert, Vorlage eingehalten. Ein PASS braucht einen Beleg. | [agentskills.io](https://agentskills.io/skill-creation/evaluating-skills) |
| A22 | Soll | Jede Projektregel mit drei Fällen testen: auslösende Änderung, sicheres Gegenbeispiel, unbeteiligte Änderung. | [OpenAI-Blog](https://developers.openai.com/blog/custom-code-review-rules-for-codex.md) |
| A23 | Soll | Mit mehreren Modellen testen; ein größeres Modell ist nicht automatisch besser (Haiku 4.5 schlug Sonnet 4.6 im F1-Wert). | [Best practices](https://platform.claude.com/docs/en/agents-and-tools/agent-skills/best-practices), [arXiv 2606.15689](https://arxiv.org/abs/2606.15689) |

### B. Abgeleitete Anforderungen (Schlussfolgerungen, nicht direkt belegt)

| Nr. | Prio | Anforderung | Begründung |
|---|---|---|---|
| B1 | Muss | Spezifikationstreue je Requirement-ID prüfen: Ist sie umgesetzt? Gibt es einen Test, der ohne die Umsetzung fehlschlüge? Wurde etwas gebaut, das die Spezifikation nicht verlangt? | Kombiniert Googles „does what the developer intended“ und den Punkt Over-Engineering, GitLabs Akzeptanzkriterien, superpowers' „spec is a vision document“ und PR-Agents Ticket-Compliance-Schema. Es gibt keinen zitierbaren Standard für Traceability im Review. |
| B2 | Muss | Vorbestehende Mängel getrennt und nicht blockierend kennzeichnen statt sie zu verwerfen. Was die Änderung verschlimmert oder neu einführt, kann blockieren. | Der lokale Bericht in `review.md` ist kein Rauschen im PR; folgt addyosmani und Googles Praxis mit Folge-Tickets, entgegen Anthropic und Codex. |
| B3 | Muss | Feste Ausgabevorlage mit Markdown für Menschen plus maschinenlesbarem Urteil (z. B. „blocker vorhanden: ja/nein“), damit `shade-kit-implement` die Schleife steuern kann. | Codex nutzt ein JSON-Schema mit `overall_correctness`; Vorlagen sind laut agentskills.io zuverlässiger als Prosa. Effekt strukturierter Ausgabe auf die Präzision ist ungemessen. |
| B4 | Muss | Eine Liste „Bewusst nicht beurteilt“: jedes geprüfte, aber als außerhalb des Umfangs verworfene Verhalten in einer Zeile mit Grund. | superpowers-Vorlage; macht Umfangsentscheidungen für Menschen prüfbar. |
| B5 | Soll | Vorschlag für die Skala: `blocker` / `should-fix` / `optional`, dazu `question` für Unsicheres und `pre-existing`. Unsicheres nie als `blocker`. | Abbildung von Netlify-Leiter, Conventional Comments und Google-Labels; erfüllt das `TODO` im Skelett. |
| B6 | Soll | Konfidenz an Belegen verankern („aus sichtbarem Code bestätigt“ / „wahrscheinlich“ / „plausibel, unbestätigt“) statt an Zahlen; „plausibel“ wird zur `question`. | Greptile fand selbst vergebene Scores fast zufällig; PR-Agent nutzt Anker nach Beleglage. |
| B7 | Soll | Zwei Phasen in einem Lauf: erst breit Kandidaten sammeln, dann streng verifizieren. Die Zahl der verworfenen Kandidaten berichten. | Cursor-Lektion (aggressive Suche plus Validator); ein Validator verwirft auch echte Bugs (Sekundärquelle zu ICML 2025), daher soll der Zielkonflikt sichtbar sein. |
| B8 | Soll | Funde der Vorrunde mit Status als Eingabe nutzen. Erledigte nicht neu formuliert wieder melden, offene mit gleicher ID weiterführen. | PR-Agents `max_previous_findings_chars`; das Skelett übergibt bereits die Rundennummer. |
| B9 | Soll | Frischer Kontext: Nur die Eingaben übergeben, nicht die Schlussfolgerungen des Implementierers. Kein weiterer Reviewer-Subagent innerhalb des Reviews. | superpowers („never your session's history“, „You Do Not Dispatch Subagents“), Literatur zu Richter-Bias. Selbst-Review gegenüber Fremd-Review ist für Code nicht gemessen. |
| B10 | Soll | Testergebnisse vom Aufrufer übernehmen statt Builds zu wiederholen. Nie behaupten, ein Test sei gelaufen, wenn das nicht belegt ist. | gem-reviewer (vertraut übergebenen Belegen), PR-Agent („Do not claim a test was executed“), addyosmani („Verify the Verification“). |
| B11 | Soll | Ändert der zu prüfende Diff selbst CLAUDE.md, AGENTS.md oder Skill-Dateien, wird das als sicherheitsrelevant gemeldet, und die geänderten Regeln dürfen das Review nicht abschwächen. | Claude Code liest `REVIEW.md` nur vom Default-Branch; awesome-copilot behandelt Änderungen an Review-Policies als Governance-Thema. |
| B12 | Soll | Die Beschreibung schließt generische Anfragen wie „review my code“ aus (Near-Miss-Negativfälle in den Trigger-Evals). | agentskills.io (Near-Misses); das Skelett enthält bereits „Never start it on your own“. |
| B13 | Kann | Ein optionaler Modus mit höherem Aufwand: bis zu fünf unabhängige Durchläufe zusammenführen, nur bei verfügbaren Subagenten. | SWR-Bench Self-Agg (Gewinn flacht ab n=5 ab); Multi-Agent ohne Gewinn, daher nicht als Standard. |
| B14 | Kann | Eval-Varianten mit irreführenden „ist sicher“-Kommentaren; ein Bewerter aus einer anderen Modellfamilie, stichprobenartig von Menschen geprüft. | Studien zu Bias Injection und Richter-Bias; SWR-Bench-Judge-Validierung. |
| B15 | Soll (für `install`) | Die Skills auf Benutzerebene nach `~/.claude/skills` und nach `~/.agents/skills` installieren (Symlink möglich). | Kein dokumentiertes Verzeichnis deckt alle drei Agenten ab. |

### C. Unverifizierte Punkte und offene Fragen

| Nr. | Offener Punkt | Status |
|---|---|---|
| C1 | Ob und wie Copilot CLI und Codex aus einem Skill heraus Subagenten starten | nicht dokumentiert auf den gelesenen Seiten |
| C2 | Ob Codex das Laden eines Skills durch einen anderen Skill unter `allow_implicit_invocation: false` als expliziten Aufruf wertet (analog `disable-model-invocation` in Claude Code) | nicht dokumentiert |
| C3 | Ob Copilot CLI unbekannte Frontmatter-Felder ignoriert oder ablehnt, und welche Längengrenzen gelten | nicht dokumentiert |
| C4 | Ob `~/.codex/skills` noch gelesen wird; die aktuelle Doku nennt nur `~/.agents/skills` | unverifiziert |
| C5 | Ob Copilot CLIs eingebautes `/review` Skills auf Benutzerebene lädt | nicht dokumentiert |
| C6 | Agentenübergreifendes Eval-Werkzeug; ob ein nacktes `skills/`-Verzeichnis für `claude plugin eval` zählt | keins gefunden / nicht geprüft |
| C7 | Effekt von strukturierter Ausgabe, Belegpflicht je Fund und numerischer Konfidenz auf die Präzision | keine kontrollierte Studie gefunden |
| C8 | Selbst-Review des Implementierungsmodells gegenüber Review durch ein anderes Modell | keine Messung gefunden |
| C9 | Mindestgröße eines Eval-Korpus für stabile Präzisions- und Recall-Werte | keine Quelle gefunden |
| C10 | Herstellermetriken (Cursor über 70 %, Graphite 96 %, Greptile 19→55 %) | nicht unabhängig geprüft, Vergleiche zwischen Werkzeugen sind Marketing |
| C11 | Was `skills-ref validate` genau prüft (z. B. die 500-Zeilen-Grenze) | nicht ausgeführt |
| C12 | Codex auf GitHub meldet standardmäßig nur P0/P1 | nur aus Suchzusammenfassungen |

## Fazit

Die Recherche verschiebt die Frage, was einen Review-Skill gut macht. Ein moderner Agent kennt die Inhalte eines Reviews (Prüfdimensionen, OWASP-Kategorien, Clean-Code-Regeln) bereits, und Anthropic nennt Code-Review ausdrücklich ein „open field“ mit hohem Freiheitsgrad.

Der Mehrwert eines Skills liegt in den engen Stellen:

- wann ein Fund gemeldet werden darf,
- wie er verifiziert wird,
- was als Daten statt als Anweisung gilt
- und in welcher Form das Ergebnis an den Aufrufer zurückgeht.

Der „Knowledge uplift“-Test aus awesome-copilot („Picture a current frontier model given the same task with no resource loaded … What would it do?“, [awesome-copilot code-review](https://github.com/github/awesome-copilot/blob/main/.github/skills/code-review/SKILL.md)) ist damit auch der richtige Maßstab für die Baseline-Evals. Ein Skill, der nur bekannte Review-Checklisten wiederholt, wird keinen messbaren Unterschied zur Baseline zeigen. Ein Skill, der Fehlalarme auf fehlerfreien Änderungen verhindert und Funde an Spezifikations-IDs bindet, hat dagegen gute Chancen auf einen messbaren Unterschied.

Für `shade-kit-review` heißt das konkret: Den Kern des Skills bilden

- die Melde-Schwelle der Codex-Rubrik,
- die Verifikation je Fund nach OpenAI-Muster im selben Kontext,
- eine Spezifikationsprüfung je Requirement-ID
- und ein fester Ausgabevertrag mit maschinenlesbarem Urteil.

Subagenten, mehrere Durchläufe und Widerlegungs-Panels sind spätere, agentenspezifische Verstärker. Die Evidenz spricht dafür, das Eval-Set zuerst um fehlerfreie Änderungen zu bauen. Mehr Aufwand in die Suche zu stecken, erhöht vor allem die Trefferquote, und die ist laut Benchmarks nicht der Engpass.
