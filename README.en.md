# SCIpower · Orbit Atlas

[中文版](README.md) · [Download for Windows](https://github.com/StarlitPupils/SCIpower/releases/latest) · [v1.0.0 release notes](releases/v1.0.0.md)

Orbit Atlas is a local-first Windows desktop study planner with a Chinese interface. Its Computer Science and Artificial Intelligence template spans 8 dimensions, 39 branches and 242 topics, each with a task for checking understanding. You can also create a subject with your own dimensions.

## Get started

1. Download the Windows ZIP from Releases, extract it and open `SCIpower.exe`. The application requires Windows 10 or 11 with .NET Framework 4.8 or later.
2. Open a subject and add books, courses or projects to the completed, active or planned shelf. Review any title-based topic suggestions against the chapters you actually studied.
3. Open the roadmap to explore the interactive mind map. Click a dimension, branch or topic, search the catalog, zoom, or use Back or Alt+Left. A topic view shows required prerequisites, helpful background and downstream applications. Export the current view or the full map as SVG.
4. Open the next-step recommendations to compare six directions. You can choose a goal from the candidates or from any remaining topic. The panel compares the baseline and goal-adjusted shares within the same candidate set. With fewer than six topics left, it shows all of them.

## Reading records

Both active and archived books accept current and total page counts. Reaching the last page automatically archives an active book. You can archive selected chapters at partial progress and continue logging the actual page. A partial record contributes partial evidence. A linked topic satisfies a prerequisite once it has a completed record at full progress.

Changes to page, total, unit or shelf are timestamped. Each history entry preserves the page count, total and status at that time. Dates are stored in UTC and displayed in local time. Legacy records keep their original page counts. Their timestamp history starts with the next change.

## How directions are ranked

The catalog has 450 required edges and 173 helpful links. The full route follows a topological order over required edges. Helpful background contributes to the ranking without blocking a topic.

| Baseline factor | Weight | Evidence |
| --- | ---: | --- |
| Prerequisite readiness | 26% | Completion and progress of direct requirements |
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

GPT-6.2 Astra is the reference for 100 points. The default is a record-based estimate. You can enter learner and model results from the same assessment and identify the topics actually tested for manual calibration. Select a dimension to inspect its branches and gaps.

## Local storage and updates

Books, notes, progress history, chosen goals and assessment results are stored under `%LOCALAPPDATA%\SCIpower`. Each subsequent save retains the previous XML version as a `.bak` file. Charts are exported to the `星序图表` folder in Windows Pictures. To move records to another computer, exit the app and copy the entire study-data directory.

The manual update check requests public release metadata from this project's GitHub Releases API. To update, exit the existing application and replace the executable with the new release. The new version opens the same local records.

## Build and package

Run these commands in Windows PowerShell. The build uses the .NET Framework compiler included with Windows.

```powershell
.\build.ps1
.\test.ps1
.\package.ps1
```

Outputs are written to `dist`. Packaging reads the executable's version, requires the corresponding bilingual release notes and generates a ZIP with a SHA-256 checksum.

The December 2026 curriculum snapshot can be extended locally. [CC2020](https://www.acm.org/binaries/content/assets/education/curricula-recommendations/cc2020.pdf) · [CS2023](https://csed.acm.org/knowledge-areas/) · [AAAI research areas](https://aaai.org/conference/aaai/aaai-27/areas-and-topics/) · [Stanford CS336](https://cs336.stanford.edu/) · [Stanford CS329Z](https://cs329z.stanford.edu/)
