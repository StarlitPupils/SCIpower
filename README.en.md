# SCIpower · Orbit Atlas

[中文版](README.md) · [Download for Windows](https://github.com/StarlitPupils/SCIpower/releases/latest) · [v1.1.0 release notes](releases/v1.1.0.md)

Orbit Atlas is a local-first Windows study planner with a Chinese interface. Both built-in subjects have six sections for completed, planned and active studies, a roadmap, assessment and a topic catalog. You can also create custom subjects.

| Subject | Dimensions | Branches | Offline topics | Undergraduate | Master's | Doctoral | Postdoctoral |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Computer Science and Artificial Intelligence | 8 | 55 | 306 | 126 | 125 | 39 | 16 |
| Mathematics | 8 | 57 | 342 | 118 | 146 | 50 | 28 |

## Get started

1. Download the Windows ZIP from Releases, extract it and open `SCIpower.exe`. The application requires Windows 10 or 11 with .NET Framework 4.8 or later.
2. Open a subject and add books, courses or projects to the completed, active or planned shelf. Review any title-based topic suggestions against the chapters you actually studied.
3. Open Roadmap for the horizontal learning route. Columns advance from prerequisites to applications. Fields at the same depth can progress in parallel. Hover over a group to inspect its links or click it to see its topics and related fields. Switch to all topics or enable all connections for the full detail.
4. Open the next-step recommendations to compare six directions. You can choose a goal from the candidates or from any remaining topic. The panel compares the baseline and goal-adjusted shares within the same candidate set. With fewer than six topics left, it shows all of them.
5. In Mind Map, drill into areas, branches and topics. The map redistributes nodes across the available width and height when the window is resized or restored. The map toolbar has its own Back button for retracing searches and cross-branch visits. Fit to Window brings the whole current neighborhood into view.
6. Knowledge Points, the sixth subject module, includes planned, active and completed topics. Filter by area and study stage, sort difficulty in either direction or sort by prerequisite depth. The filtered list can be exported.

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

Computing has 599 required and 178 helpful links. Mathematics has 803 required and 335 helpful links. Both use the same algorithm with separate learning histories. The full route follows a topological order over required edges. Helpful background contributes to the ranking without blocking a topic.

| Baseline factor | Weight | Evidence |
| --- | ---: | --- |
| Prerequisite readiness | 26% | Continuous completion and progress of direct requirements |
| Difficulty fit | 16% | Distance from the learner's current level, prioritizing evidence from the same branch |
| Continuity | 14% | Progress, existing plans and activity with a 30-day half-life |
| Related learning | 14% | Coverage of graph neighbors and peers in the same branch |
| Path compactness | 12% | Shortest distance to prior learning and the number of outstanding prerequisite topics |
| Helpful background | 8% | Coverage of supporting topics, with a neutral value when none are specified |
| Downstream value | 10% | Log-scaled count of unfinished direct successors |

With a chosen goal, the baseline factors contribute 76% and graph affinity to the goal contributes 24%. A missing requirement multiplies the fit score by `0.48 + 0.27 × readiness` and caps it at 56. The panel identifies the missing prerequisites and a feasible starting topic.

Candidate selection favors ready topics and diversity across areas and branches. The chosen goal and its actionable prerequisite are retained. Scores are converted to relative shares with `exp(fit / 16)` and rounded by largest remainder to a total of 100.0%. These percentages express priority within the displayed group. The heuristic weights have yet to be calibrated against learning outcomes.

## Assessment

Each radar axis includes every topic in its dimension. Unstudied topics remain in the denominator. Reading, recall, independent exercises and projects contribute different evidence weights. Each topic counts its strongest record once. A difficulty-weighted average is compressed with an exponent of 1.6 and scaled to 0–100.

GPT-6.2 Astra is the reference for 100 points. The default is a record-based estimate. You can enter learner and model results from the same assessment and identify the topics actually tested for manual calibration.

Select an axis on the overview or a dimension button to open its branch radar chart. In Artificial Intelligence, for example, statistical learning, generative models and foundation model systems have separate axes. Each branch uses the same 0–100 scoring formula over its own topics. Calibration applies only to topics covered by the recorded assessment. The parent score is calculated over all topics in the dimension.

Click a branch axis to open its mind map or select its detail row to visit the first unfinished topic. The overview and the current branch chart each have a one-click SVG export with full names, scores, completion counts and calibration coverage. Custom dimensions with one or two branches use horizontal bars on the same scale.

## Local storage and updates

Books, notes, progress history, chosen goals and assessment results are stored under `%LOCALAPPDATA%\SCIpower`. Each subsequent save retains the previous XML version as a `.bak` file. Charts are exported to the `星序图表` folder in Windows Pictures. To move records to another computer, exit the app and copy the entire study-data directory.

Computing keeps its original `library.xml`. Mathematics creates `mathematics.xml` on first save. Each custom subject retains its `subject-*.xml` file. A pre-existing custom subject named 数学 appears as 数学（自定义） and stays separate. Return to 模板库 to switch subjects.

The two feeds use `frontier.xml` and `mathematics-frontier.xml` respectively. Offline sessions use the last successful result. A paper linked to a record, goal, custom topic or calibration is also preserved in the local study file. Feed requests use fixed public URLs and carry no learning records. The manual software update check requests public release metadata from this project's GitHub Releases API. To update, exit the existing application and replace the executable with the new release. The new version opens the same local records.

## Build and package

Run these commands in Windows PowerShell. The build uses the .NET Framework compiler included with Windows.

```powershell
.\build.ps1
.\test.ps1
.\package.ps1
```

Outputs are written to `dist`. Packaging reads the executable's version, requires the corresponding bilingual release notes and generates a ZIP with a SHA-256 checksum.

The built-in curriculum uses a December 2026 baseline and supports local additions. [CC2020](https://www.acm.org/binaries/content/assets/education/curricula-recommendations/cc2020.pdf) · [CS2023](https://csed.acm.org/knowledge-areas/) · [AAAI research areas](https://aaai.org/conference/aaai/aaai-27/areas-and-topics/) · [Stanford CS336](https://cs336.stanford.edu/) · [Stanford CS329Z](https://cs329z.stanford.edu/)
