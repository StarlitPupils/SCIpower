# SCIpower · Orbit Atlas

[中文版](README.md) · [Download for Windows](https://github.com/StarlitPupils/SCIpower/releases/latest) · [v1.1.1 release notes](releases/v1.1.1.md)

Orbit Atlas is a local-first Windows study planner with a Chinese interface. Both built-in subjects have six sections for completed, planned and active studies, a roadmap, assessment and a topic catalog. You can also create custom subjects.

| Subject | Dimensions | Branches | Offline topics | Undergraduate | Master's | Doctoral | Postdoctoral |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Computer Science and Artificial Intelligence | 8 | 55 | 306 | 126 | 125 | 39 | 16 |
| Mathematics | 8 | 57 | 342 | 118 | 146 | 50 | 28 |

## Get started

1. Download the Windows ZIP from Releases, extract it and open `SCIpower.exe`. The application requires Windows 10 or 11 with .NET Framework 4.8 or later.
2. Open a subject and add books, courses or projects to the completed, active or planned shelf. Review any title-based topic suggestions against the chapters you actually studied.
3. Open Roadmap for the horizontal learning route. Columns advance from prerequisites to applications. Fields at the same depth can progress in parallel. Hover over a group to inspect its links or click it to see its topics and related fields. Switch to all topics or enable all connections for the full detail.
4. Next-step recommendations show an independent rating for each of up to six directions. Switch to normalized shares or select a goal to compare baseline and goal-adjusted ratings within the same group.
5. In Mind Map, drill into areas, branches and topics. The map redistributes nodes across the available width and height when the window is resized or restored. The map toolbar has its own Back button for retracing searches and cross-branch visits. Fit to Window brings the whole current neighborhood into view.
6. Knowledge Points, the sixth subject module, includes planned, active and completed topics. Filter by area and study stage, sort difficulty in either direction or sort by prerequisite depth. The filtered list can be exported.
7. In Assessment → 知识点自测, select a topic, follow its task and record the result. You can review and correct previous attempts.

The top-right 动效 switch controls starlight, electron and satellite orbits, gauges, radar ticks and route animation. The preference stays on this computer. Turning off Windows interface animations keeps the charts and completed routes visible without motion.

## Start with Mathematics

Select 数学 in the template library. Its eight dimensions cover foundations and logic, algebra and representation theory, number theory and arithmetic geometry, analysis and differential equations, geometry and topology, probability and statistics, discrete mathematics and optimization, and computational and applied mathematics. The branch index under 来源与评分口径 opens the corresponding mind map.

Try adding *Linear Algebra* to the active shelf. Review the suggested topics and keep only the chapters you studied. Open the algebra and representation theory axis to compare linear algebra, group theory and field theory. Set Galois correspondence as a goal to see which prerequisites you still need, including splitting fields and quotient groups.

## Horizontal routes and completion

The first column holds topics with no required prerequisites. Each subsequent topic sits one column beyond its deepest required parent. Solid lines show requirements and dashed lines show helpful links, including links between parallel fields. The overview highlights representative connections between neighboring columns and within a layer. Hover or focus a group to reveal its enabled connections, then open it to inspect the actual topics.

A node lights up once it and all of its required ancestors have been completed. In A → B → C → D, completing A, B and D illuminates A → B. Once C is finished, the beam reaches D. A join needs every required input. Other branches can light up independently. Overview cards count connected topics within each group. The pulsing cyan links become steady when Windows interface animations are disabled. Export the displayed route or the complete topic-level graph to SVG.

## Curriculum stages and research updates

Each dimension in both subjects covers all four stages. Every topic has a task to check understanding. Postdoctoral tasks emphasize independent replication and the limits of a result. Stage, difficulty and prerequisite assignments are study guidance developed for this app. They do not certify academic qualifications.

- Computing draws on [CS2023](https://csed.acm.org/), [CMU doctoral research areas](https://www.cs.cmu.edu/education/phd/) and [Stanford CS336](https://cs336.stanford.edu/).
- Mathematics draws on [MSC2020](https://msc2020.org/), [MIT Course 18](https://math.mit.edu/academics/undergrad/major/course18/index.html) and [MIT mathematics doctoral qualifying exams](https://math.mit.edu/academics/grad/phd/timeline/quals.html).

Orbit Atlas checks both arXiv caches at startup and every 15 minutes while running. Manually refresh the current subject in Knowledge Points → Research Reading. Each feed keeps up to six recent papers per [primary category](https://arxiv.org/category_taxonomy), deduplicates arXiv IDs and prefers newer versions.

- Computing covers algorithms, architecture, distributed computing, programming languages, databases, machine learning, logic and human-computer interaction.
- Mathematics covers logic, representation theory, number theory, classical analysis and ODEs, differential geometry, probability, combinatorics and numerical analysis.

Updates follow [arXiv announcement batches](https://info.arxiv.org/help/rss.html). Each preprint becomes a research-reading topic in the map, route, recommendations and assessment, with a date, link, prerequisites and a verification task. L5 describes the task's difficulty. Check claims against the cited preprint and subsequent publications.

## Reading records

Both active and archived books accept current and total page counts. Reaching the last page automatically archives an active book. You can archive selected chapters at partial progress and continue logging the actual page. A partial record contributes partial evidence. A linked topic satisfies a prerequisite once it has a completed record at full progress.

Changes to page, total, unit or shelf are timestamped. Each history entry preserves the page count, total and status at that time. Dates are stored in UTC and displayed in local time. Legacy records keep their original page counts. Their timestamp history starts with the next change.

## How directions are ranked

**Independent ratings** are the default. Each direction receives a score from 0 to 100%, with 100% indicating the highest priority. Changing only the number of displayed candidates leaves individual scores unchanged. A single remaining direction can have a rating of 63.2% and a normalized share of 100.0%.

**Normalized shares** retain the previous calculation. Each weight is `exp(fit / 16)` divided by the sum of weights in the group. Largest-remainder rounding gives exactly 100.0% for each column. Switching modes keeps the candidates, order and goal intact. Both views export to SVG. Neither measure estimates the probability of success.

Computing has 599 required and 178 helpful links. Mathematics has 803 required and 335 helpful links. Both use the same algorithm with separate learning histories. The full route follows a topological order over required edges. Helpful background contributes to the ranking without blocking a topic.

| Baseline factor | Weight | Evidence |
| --- | ---: | --- |
| Prerequisite readiness | 26% | 70% over the full prerequisite chain and 30% from the weakest direct requirement |
| Difficulty fit | 16% | Distance from the learner's current level, prioritizing evidence from the same branch |
| Continuity | 14% | 70% progress, 20% recent progress logs or self-tests with a 30-day half-life, and 10% existing records |
| Related learning | 14% | 70% familiarity with neighbors and 30% with topics in the same branch |
| Path compactness | 12% | Shortest distance to prior learning and the number of outstanding prerequisite topics |
| Helpful background | 8% | Coverage of supporting topics, with a neutral value when none are specified |
| Downstream value | 10% | Credit for each unfinished successor discounted by its other gaps |

Shared ancestors count once, weighted by inverse shortest prerequisite distance. Completed paths get a completion factor of 1, while gaps use 0.6 times progress. Readiness credit is the completion factor times `0.55 + 0.45 × evidence`. Topics without requirements start fully ready. Familiarity combines 45% progress and 55% assessed evidence. Each unfinished direct successor contributes `1 / (1 + other missing requirements)`. For total u, downstream value is `u / (u + 3)`.

With a chosen goal, the baseline factors contribute 76% and graph affinity to the goal contributes 24%. A missing requirement multiplies the fit score by `0.48 + 0.27 × readiness` and caps it at 56. The panel identifies the missing prerequisites and a feasible starting topic.

The board prioritizes actionable directions across fields and keeps the selected goal and its first reachable step. Open 目标依据 to browse missing prerequisites by layer and jump to the starting topic. Each card also shows its individual factor contributions on request.

## Assessment

**[GPT-6.3 Astra](https://deploymentsafety.openai.com/gpt-6-3-astra/agentic-safe-completions) is the reference for 100 points.** Scores are estimated locally. The app sends no questions to a model. For manual calibration, use identical questions, time limits, tools and grading rules. Only covered topics receive `min(1, learner score / GPT-6.3 Astra score)`. The reference score must be positive. GPT-6.2 Astra results from v1.1.0 and earlier remain visible in 查看旧版校准. You can reuse the topic selection and enter new scores. Until then, study records and self-tests determine the estimate.

1. **Study evidence.** Each topic takes the strongest linked record. Multiply progress by 0.28 for reading, 0.43 for recall, 0.62 for exercises or 0.78 for project verification. Incomplete records receive a further factor of 0.65, including partially read books moved to the completed shelf.
2. **Self-tests.** Log the task, number correct, total questions or rubric points, and how the work was checked. Group results by local date. Retain the full history and use the latest five practice days for scoring. Each day's adjusted accuracy divides weighted successes by total attempts. Closed-book recall, independent problems and transfer tasks carry factors of 0.55, 0.80 and 0.95. Average daily results using up to ten attempts per day and a weight of four for study evidence. With no tests, use study evidence directly. Self-tests leave pages, shelf status and path completion unchanged.
3. **Review.** Below 70% on the latest practice day, review the next day. At least five attempts and 85% accuracy on each of the last two practice days extend the interval to 21 days. Otherwise it is seven days. Due reviews appear in Assessment and Next Steps.
4. **Aggregation.** Unstudied topics without evidence contribute zero. Each branch and dimension uses all its topics, weighted by difficulty from 1 to 5. The score is `100 × weighted mean^1.6`. The overall score averages dimensions equally. The charts report distinct tested topics, topics tested across dates and completed topics with prerequisite gaps.

The design draws on meta-analyses of [retrieval practice](https://pubmed.ncbi.nlm.nih.gov/25150680/) and [distributed practice](https://pubmed.ncbi.nlm.nih.gov/16719566/). Users check their own results. Weights, review intervals and score compression are heuristics that have yet to be calibrated against learning outcomes.

Select an axis on the overview or a dimension button to open its branch radar chart. In Artificial Intelligence, for example, statistical learning, generative models and foundation model systems have separate axes. Each branch uses the same 0–100 scoring formula over its own topics. Calibration applies only to topics covered by the recorded assessment. The parent score is calculated over all topics in the dimension.

Click a branch axis to open its mind map or select its detail row to visit the first unfinished topic. The overview and the current branch chart each have a one-click SVG export with full names, scores, completion counts and calibration coverage. Custom dimensions with one or two branches use horizontal bars on the same scale.

## Local storage and updates

Books, notes, progress history, chosen goals, self-test history and assessment results are stored under `%LOCALAPPDATA%\SCIpower`. Each subsequent save retains the previous XML version as a `.bak` file. Charts are exported to the `星序图表` folder in Windows Pictures. To move records to another computer, exit the app and copy the entire study-data directory.

Computing keeps its original `library.xml`. Mathematics creates `mathematics.xml` on first save. Each custom subject retains its `subject-*.xml` file. A pre-existing custom subject named 数学 appears as 数学（自定义） and stays separate. Return to 模板库 to switch subjects.

The two feeds use `frontier.xml` and `mathematics-frontier.xml` respectively. Offline sessions use the last successful result. A paper linked to a record, goal, custom topic, self-test or calibration is also preserved in the local study file. Feed requests use fixed public URLs and carry no learning records. The manual software update check requests public release metadata from this project's GitHub Releases API. To update, exit the existing application and replace the executable with the new release. The new version opens the same local records.

## Build and package

Run these commands in Windows PowerShell. The build uses the .NET Framework compiler included with Windows.

```powershell
.\build.ps1
.\test.ps1
.\package.ps1
```

Outputs are written to `dist`. Packaging reads the executable's version, requires the corresponding bilingual release notes and generates a ZIP with a SHA-256 checksum.

The built-in curriculum uses a December 2026 baseline and supports local additions. [CC2020](https://www.acm.org/binaries/content/assets/education/curricula-recommendations/cc2020.pdf) · [CS2023](https://csed.acm.org/knowledge-areas/) · [AAAI research areas](https://aaai.org/conference/aaai/aaai-27/areas-and-topics/) · [Stanford CS336](https://cs336.stanford.edu/) · [Stanford CS329Z](https://cs329z.stanford.edu/)
