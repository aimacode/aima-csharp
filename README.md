# aima-csharp [![tests](https://github.com/aimacode/aima-csharp/actions/workflows/tests.yml/badge.svg)](https://github.com/aimacode/aima-csharp/actions/workflows/tests.yml) [![license](https://img.shields.io/github/license/aimacode/aima-csharp)](LICENSE)

C# code for the book *[Artificial Intelligence: A Modern Approach](https://aima.cs.berkeley.edu)*.

## Installation

The code needs the [.NET SDK](https://dotnet.microsoft.com/download) 10 or later. The library is the project `aima` (namespaces `aima.core...`), and its tests, written with xUnit, are the project `aima.Tests`; the data sets come from [aima-data](https://github.com/aimacode/aima-data), a submodule:

```sh
git clone --recurse-submodules https://github.com/aimacode/aima-csharp.git
cd aima-csharp
dotnet test aima.Tests/aima.Tests.csproj
```

To use the library from a project of your own, add a reference to it:

```sh
dotnet add <your-project>.csproj reference <path-to>/aima-csharp/aima/aima.csproj
```

## Index of algorithms

One row per algorithm, in the order of the book, with the same rows in every [aimacode](https://github.com/aimacode) repository. Figure is the figure of the 4th edition, or "(3e)" after the figure of an algorithm whose pseudocode is only in the 3rd edition; § gives the section of the 4th edition for an algorithm described in the text, and — marks an algorithm that is not in the book. The names link to the pseudocode in [aima-pseudocode](https://github.com/aimacode/aima-pseudocode).

| Figure | Name (in 4th edition) | Code | Tests |
|:------:|:----------------------|:-----|:------|
| 2.7 | [TABLE-DRIVEN-AGENT](https://github.com/aimacode/aima-pseudocode/blob/master/md/Table-Driven-Agent.md) | [`TableDrivenAgentProgram`](aima/agent/impl/aprog/TableDrivenAgentProgram.cs) | [`AgentsExtrasTest.cs`](aima.Tests/AgentsExtrasTest.cs) |
| 2.8 | [REFLEX-VACUUM-AGENT](https://github.com/aimacode/aima-pseudocode/blob/master/md/Reflex-Vacuum-Agent.md) | [`ReflexVacuumAgent`](aima/environment/vacuum/ReflexVacuumAgent.cs) | [`ReflexVacuumAgentTest.cs`](aima.Tests/ReflexVacuumAgentTest.cs) |
| 2.10 | [SIMPLE-REFLEX-AGENT](https://github.com/aimacode/aima-pseudocode/blob/master/md/Simple-Reflex-Agent.md) | [`SimpleReflexAgentProgram`](aima/agent/impl/aprog/SimpleReflexAgentProgram.cs) | [`AgentsExtrasTest.cs`](aima.Tests/AgentsExtrasTest.cs) |
| 2.12 | [MODEL-BASED-REFLEX-AGENT](https://github.com/aimacode/aima-pseudocode/blob/master/md/Model-Based-Reflex-Agent.md) | [`ModelBasedReflexAgentProgram`](aima/agent/impl/aprog/ModelBasedReflexAgentProgram.cs) | [`AgentsExtrasTest.cs`](aima.Tests/AgentsExtrasTest.cs) |
| §2.1 | Table-Driven-Vacuum-Agent | [`TableDrivenVacuumAgent`](aima/environment/vacuum/TableDrivenVacuumAgent.cs) | [`AgentsExtrasTest.cs`](aima.Tests/AgentsExtrasTest.cs) |
| §2.4.2 | Random-Agent-Program | [`RandomAgentProgram`](aima/agent/impl/aprog/RandomAgentProgram.cs) | [`AgentsExtrasTest.cs`](aima.Tests/AgentsExtrasTest.cs) |
| §2.4.2 | Random-Vacuum-Agent | [`RandomVacuumAgent`](aima/environment/vacuum/RandomVacuumAgent.cs) | [`AgentsExtrasTest.cs`](aima.Tests/AgentsExtrasTest.cs) |
| §2.4.3 | Model-Based-Vacuum-Agent | [`ModelBasedVacuumAgent`](aima/environment/vacuum/ModelBasedVacuumAgent.cs) | [`AgentsExtrasTest.cs`](aima.Tests/AgentsExtrasTest.cs) |
| — | Environment-Simulator | [`EnvironmentSimulator`](aima/agent/impl/EnvironmentSimulator.cs) | [`AgentsExtrasTest.cs`](aima.Tests/AgentsExtrasTest.cs) |
| 3.7 | [BEST-FIRST-SEARCH](https://github.com/aimacode/aima-pseudocode/blob/master/md/Tree-Search-and-Graph-Search.md) | [`BestFirstSearch`](aima/search/informed/BestFirstSearch.cs) | [`InformedSearchTest.cs`](aima.Tests/InformedSearchTest.cs) |
| 3.9 | [BREADTH-FIRST-SEARCH](https://github.com/aimacode/aima-pseudocode/blob/master/md/Breadth-First-Search.md) | [`BreadthFirstSearch`](aima/search/uninformed/BreadthFirstSearch.cs) | [`UninformedSearchTest.cs`](aima.Tests/UninformedSearchTest.cs) |
| 3.9 | [UNIFORM-COST-SEARCH](https://github.com/aimacode/aima-pseudocode/blob/master/md/Uniform-Cost-Search.md) | [`UniformCostSearch`](aima/search/uninformed/UniformCostSearch.cs) | [`UninformedSearchTest.cs`](aima.Tests/UninformedSearchTest.cs) |
| 3.12 | [DEPTH-LIMITED-SEARCH](https://github.com/aimacode/aima-pseudocode/blob/master/md/Depth-Limited-Search.md) | [`DepthLimitedSearch`](aima/search/uninformed/DepthLimitedSearch.cs) | [`UninformedSearchTest.cs`](aima.Tests/UninformedSearchTest.cs) |
| 3.12 | [ITERATIVE-DEEPENING-SEARCH](https://github.com/aimacode/aima-pseudocode/blob/master/md/Iterative-Deepening-Search.md) | [`IterativeDeepeningSearch`](aima/search/uninformed/IterativeDeepeningSearch.cs) | [`UninformedSearchTest.cs`](aima.Tests/UninformedSearchTest.cs) |
| 3.14 | [BIBF-SEARCH](https://github.com/aimacode/aima-pseudocode/blob/master/md/BiBF-Search.md) | [`BidirectionalBestFirstSearch`](aima/search/uninformed/BidirectionalBestFirstSearch.cs) | [`UninformedSearchTest.cs`](aima.Tests/UninformedSearchTest.cs) |
| 3.22 | [RECURSIVE-BEST-FIRST-SEARCH](https://github.com/aimacode/aima-pseudocode/blob/master/md/Recursive-Best-First-Search.md) | [`RecursiveBestFirstSearch`](aima/search/informed/RecursiveBestFirstSearch.cs) | [`InformedSearchTest.cs`](aima.Tests/InformedSearchTest.cs) |
| 3.1 (3e) | [SIMPLE-PROBLEM-SOLVING-AGENT](https://github.com/aimacode/aima-pseudocode/blob/master/md/Simple-Problem-Solving-Agent.md) | [`SimpleProblemSolvingAgent`](aima/search/framework/SimpleProblemSolvingAgent.cs) | [`SearchExtrasTest.cs`](aima.Tests/SearchExtrasTest.cs) |
| 3.7 (3e) | [TREE-SEARCH](https://github.com/aimacode/aima-pseudocode/blob/master/md/Tree-Search-and-Graph-Search.md) | [`TreeSearch`](aima/search/framework/qsearch/TreeSearch.cs) | [`UninformedSearchTest.cs`](aima.Tests/UninformedSearchTest.cs) |
| 3.7 (3e) | [GRAPH-SEARCH](https://github.com/aimacode/aima-pseudocode/blob/master/md/Tree-Search-and-Graph-Search.md) | [`GraphSearch`](aima/search/framework/qsearch/GraphSearch.cs) | [`SearchExtrasTest.cs`](aima.Tests/SearchExtrasTest.cs) |
| §3.1 | Romania | [`SimplifiedRoadMapOfPartOfRomania`](aima/environment/map/SimplifiedRoadMapOfPartOfRomania.cs) | [`RomaniaMapTest.cs`](aima.Tests/RomaniaMapTest.cs) |
| §3.2.1 | Eight-Puzzle | [`EightPuzzleFunctionFactory`](aima/environment/eightpuzzle/EightPuzzleFunctionFactory.cs) | [`SearchExtrasTest.cs`](aima.Tests/SearchExtrasTest.cs) |
| §3.2.1 | N-Queens-Problem | [`NQueensFunctionFactory`](aima/environment/nqueens/NQueensFunctionFactory.cs) | [`UninformedSearchTest.cs`](aima.Tests/UninformedSearchTest.cs) |
| §3.2.2 | Traveling-Salesman-Problem | [`TravelingSalesmanProblem`](aima/environment/tsp/TravelingSalesmanProblem.cs) | [`SearchExtrasTest.cs`](aima.Tests/SearchExtrasTest.cs) |
| §3.4.3 | Depth-First-Search | [`DepthFirstSearch`](aima/search/uninformed/DepthFirstSearch.cs) | [`UninformedSearchTest.cs`](aima.Tests/UninformedSearchTest.cs) |
| §3.4.5 | Bidirectional-Search | [`BidirectionalSearch`](aima/search/uninformed/BidirectionalSearch.cs) | [`UninformedSearchTest.cs`](aima.Tests/UninformedSearchTest.cs) |
| §3.5.1 | Greedy-Best-First-Search | [`GreedyBestFirstSearch`](aima/search/informed/GreedyBestFirstSearch.cs) | [`InformedSearchTest.cs`](aima.Tests/InformedSearchTest.cs) |
| §3.5.2 | A\*-Search | [`AStarSearch`](aima/search/informed/AStarSearch.cs) | [`InformedSearchTest.cs`](aima.Tests/InformedSearchTest.cs) |
| §3.5.5 | [SMA\*](https://github.com/aimacode/aima-pseudocode/blob/master/md/SMA-Star.md) | [`SMAStarSearch`](aima/search/informed/SMAStarSearch.cs) | [`InformedSearchTest.cs`](aima.Tests/InformedSearchTest.cs) |
| §3.5.5 | Iterative-Deepening-A\*-Search | [`IterativeDeepeningAStarSearch`](aima/search/informed/IterativeDeepeningAStarSearch.cs) | [`SearchExtrasTest.cs`](aima.Tests/SearchExtrasTest.cs) |
| — | Pour-Problem | [`PourProblem`](aima/environment/pour/PourProblem.cs) | [`SearchExtrasTest.cs`](aima.Tests/SearchExtrasTest.cs) |
| — | Grid-Problem | [`GridProblem`](aima/environment/grid/GridProblem.cs) | [`SearchExtrasTest.cs`](aima.Tests/SearchExtrasTest.cs) |
| 4.2 | [HILL-CLIMBING](https://github.com/aimacode/aima-pseudocode/blob/master/md/Hill-Climbing.md) | [`HillClimbingSearch`](aima/search/Local/HillClimbingSearch.cs) | [`LocalSearchTest.cs`](aima.Tests/LocalSearchTest.cs) |
| 4.4 | [SIMULATED-ANNEALING](https://github.com/aimacode/aima-pseudocode/blob/master/md/Simulated-Annealing.md) | [`SimulatedAnnealingSearch`](aima/search/Local/SimulatedAnnealingSearch.cs) | [`LocalSearchTest.cs`](aima.Tests/LocalSearchTest.cs) |
| 4.7 | [GENETIC-ALGORITHM](https://github.com/aimacode/aima-pseudocode/blob/master/md/Genetic-Algorithm.md) | [`GeneticAlgorithm`](aima/search/Local/GeneticAlgorithm.cs) | [`LocalSearchTest.cs`](aima.Tests/LocalSearchTest.cs) |
| 4.10 | [AND-OR-GRAPH-SEARCH](https://github.com/aimacode/aima-pseudocode/blob/master/md/And-Or-Graph-Search.md) | [`AndOrSearch`](aima/search/nondeterministic/AndOrSearch.cs) | [`AndOrSearchTest.cs`](aima.Tests/AndOrSearchTest.cs) |
| 4.20 | [ONLINE-DFS-AGENT](https://github.com/aimacode/aima-pseudocode/blob/master/md/Online-DFS-Agent.md) | [`OnlineDFSAgent`](aima/search/online/OnlineDFSAgent.cs) | [`SearchExtrasTest.cs`](aima.Tests/SearchExtrasTest.cs) |
| 4.23 | [LRTA\*-AGENT](https://github.com/aimacode/aima-pseudocode/blob/master/md/LRTAStar-Agent.md) | [`LRTAStarAgent`](aima/search/online/LRTAStarAgent.cs) | [`SearchExtrasTest.cs`](aima.Tests/SearchExtrasTest.cs) |
| §4.1.1 | Stochastic-Hill-Climbing | [`StochasticHillClimbingSearch`](aima/search/Local/StochasticHillClimbingSearch.cs) | [`SearchExtrasTest.cs`](aima.Tests/SearchExtrasTest.cs) |
| §4.1.1 | First-Choice-Hill-Climbing | [`FirstChoiceHillClimbingSearch`](aima/search/Local/FirstChoiceHillClimbingSearch.cs) | [`SearchExtrasTest.cs`](aima.Tests/SearchExtrasTest.cs) |
| §4.1.1 | Random-Restart-Hill-Climbing | [`RandomRestartHillClimbingSearch`](aima/search/Local/RandomRestartHillClimbingSearch.cs) | [`SearchExtrasTest.cs`](aima.Tests/SearchExtrasTest.cs) |
| §4.1.3 | Local-Beam-Search | [`LocalBeamSearch`](aima/search/Local/LocalBeamSearch.cs) | [`SearchExtrasTest.cs`](aima.Tests/SearchExtrasTest.cs) |
| §4.3.1 | Erratic-Vacuum-World | [`ErraticVacuumResultsFunction`](aima/environment/vacuum/VacuumWorldFunctions.cs) | [`AndOrSearchTest.cs`](aima.Tests/AndOrSearchTest.cs) |
| §4.5.1 | Online-Search-Problem | [`OnlineSearchProblem`](aima/search/online/OnlineSearchProblem.cs) | [`SearchExtrasTest.cs`](aima.Tests/SearchExtrasTest.cs) |
| §4.5.3 | One-Dimensional-State-Space | [`OneDimStateSpace`](aima/environment/onedim/OneDimStateSpace.cs) | [`SearchExtrasTest.cs`](aima.Tests/SearchExtrasTest.cs) |
| — | Peak-Finding-Problem | [`PeakFindingProblem`](aima/environment/grid/PeakFindingProblem.cs) | [`SearchExtrasTest.cs`](aima.Tests/SearchExtrasTest.cs) |
| 5.3 | [MINIMAX-SEARCH](https://github.com/aimacode/aima-pseudocode/blob/master/md/Minimax-Decision.md) | [`MinimaxSearch`](aima/search/adversarial/MinimaxSearch.cs) | [`MinimaxSearchTest.cs`](aima.Tests/adversarial/MinimaxSearchTest.cs) |
| 5.7 | [ALPHA-BETA-SEARCH](https://github.com/aimacode/aima-pseudocode/blob/master/md/Alpha-Beta-Search.md) | [`AlphaBetaSearch`](aima/search/adversarial/AlphaBetaSearch.cs) | [`AlphaBetaSearchTest.cs`](aima.Tests/adversarial/AlphaBetaSearchTest.cs) |
| 5.11 | [MONTE-CARLO-TREE-SEARCH](https://github.com/aimacode/aima-pseudocode/blob/master/md/Monte-Carlo-Tree-Search.md) | [`MonteCarloTreeSearch`](aima/search/adversarial/MonteCarloTreeSearch.cs) | [`AdversarialSearchTest.cs`](aima.Tests/AdversarialSearchTest.cs) |
| §5.3.2 | Alpha-Beta-Cutoff-Search | [`AlphaBetaCutoffSearch`](aima/search/adversarial/AlphaBetaCutoffSearch.cs) | [`GamesExtrasTest.cs`](aima.Tests/GamesExtrasTest.cs) |
| §5.3.2 | Iterative-Deepening-Alpha-Beta | [`IterativeDeepeningAlphaBetaSearch`](aima/search/adversarial/IterativeDeepeningAlphaBetaSearch.cs) | [`IterativeDeepeningAlphaBetaSearchTest.cs`](aima.Tests/adversarial/IterativeDeepeningAlphaBetaSearchTest.cs) |
| §5.5 | Expectiminimax | [`ExpectiminimaxSearch`](aima/search/adversarial/ExpectiminimaxSearch.cs) | [`GamesExtrasTest.cs`](aima.Tests/GamesExtrasTest.cs) |
| — | Random-Player | [`RandomPlayer`](aima/search/adversarial/RandomPlayer.cs) | [`GamesExtrasTest.cs`](aima.Tests/GamesExtrasTest.cs) |
| — | Play-Game | [`GamePlay`](aima/search/adversarial/GamePlay.cs) | [`GamesExtrasTest.cs`](aima.Tests/GamesExtrasTest.cs) |
| — | Tic-Tac-Toe | [`TicTacToeGame`](aima/environment/tictactoe/TicTacToeGame.cs) | [`GamesExtrasTest.cs`](aima.Tests/GamesExtrasTest.cs) |
| 6.3 | [AC-3](https://github.com/aimacode/aima-pseudocode/blob/master/md/AC-3.md) | [`AC3Strategy`](aima/search/csp/solver/inference/AC3Strategy.cs) | [`CspExtrasTest.cs`](aima.Tests/CspExtrasTest.cs) |
| 6.5 | [BACKTRACKING-SEARCH](https://github.com/aimacode/aima-pseudocode/blob/master/md/Backtracking-Search.md) | [`AbstractBacktrackingSolver`](aima/search/csp/solver/AbstractBacktrackingSolver.cs) | [`CspTest.cs`](aima.Tests/CspTest.cs) |
| 6.9 | [MIN-CONFLICTS](https://github.com/aimacode/aima-pseudocode/blob/master/md/Min-Conflicts.md) | [`MinConflictsSolver`](aima/search/csp/solver/MinConflictsSolver.cs) | [`CspTest.cs`](aima.Tests/CspTest.cs) |
| 6.11 | [TREE-CSP-SOLVER](https://github.com/aimacode/aima-pseudocode/blob/master/md/Tree-CSP-Solver.md) | [`TreeCspSolver`](aima/search/csp/solver/TreeCspSolver.cs) | [`CspTest.cs`](aima.Tests/CspTest.cs) |
| §6.1.1 | Map-Coloring-CSP | [`MapColoringCSP`](aima/search/csp/examples/MapColoringCSP.cs) | [`CspExtrasTest.cs`](aima.Tests/CspExtrasTest.cs) |
| §6.1.3 | Cryptarithmetic | [`NaryCSPExamples`](aima/search/csp/examples/NaryCSPExamples.cs) | [`NaryCspTest.cs`](aima.Tests/NaryCspTest.cs) |
| §6.2.6 | Sudoku | [`SudokuCSP`](aima/search/csp/examples/SudokuCSP.cs) | [`CspExtrasTest.cs`](aima.Tests/CspExtrasTest.cs) |
| §6.3.1 | Variable-And-Value-Ordering | [`CspHeuristics`](aima/search/csp/solver/CspHeuristics.cs) | [`CspExtrasTest.cs`](aima.Tests/CspExtrasTest.cs) |
| §6.3.2 | Forward-Checking | [`ForwardCheckingStrategy`](aima/search/csp/solver/inference/ForwardCheckingStrategy.cs) | [`CspTest.cs`](aima.Tests/CspTest.cs) |
| §6.3.2 | Maintaining-Arc-Consistency | [`FlexibleBacktrackingSolver`](aima/search/csp/solver/FlexibleBacktrackingSolver.cs) | [`CspTest.cs`](aima.Tests/CspTest.cs) |
| §6.4 | N-Queens-CSP | [`NQueensCSP`](aima/search/csp/examples/NQueensCSP.cs) | [`CspTest.cs`](aima.Tests/CspTest.cs) |
| §6 | Zebra | [`ZebraCSP`](aima/search/csp/examples/ZebraCSP.cs) | [`CspExtrasTest.cs`](aima.Tests/CspExtrasTest.cs) |
| — | AC-3b | [`AC3bStrategy`](aima/search/csp/solver/inference/AC3bStrategy.cs) | [`CspExtrasTest.cs`](aima.Tests/CspExtrasTest.cs) |
| — | AC-4 | [`AC4Strategy`](aima/search/csp/solver/inference/AC4Strategy.cs) | [`CspExtrasTest.cs`](aima.Tests/CspExtrasTest.cs) |
| — | Arc-Heuristics | [`ArcHeuristic`](aima/search/csp/solver/inference/ArcHeuristic.cs) | [`CspExtrasTest.cs`](aima.Tests/CspExtrasTest.cs) |
| — | N-ary-CSP | [`NaryCSP`](aima/search/csp/NaryCSP.cs) | [`NaryCspTest.cs`](aima.Tests/NaryCspTest.cs) |
| — | GAC-Domain-Splitting | [`ACSolver`](aima/search/csp/solver/ACSolver.cs) | [`NaryCspTest.cs`](aima.Tests/NaryCspTest.cs) |
| — | AC-Search-Solver | [`ACSearchSolver`](aima/search/csp/solver/ACSearchSolver.cs) | [`NaryCspTest.cs`](aima.Tests/NaryCspTest.cs) |
| — | GAC-Heuristics | [`GacHeuristic`](aima/search/csp/solver/GacHeuristic.cs) | [`NaryCspTest.cs`](aima.Tests/NaryCspTest.cs) |
| — | Crossword | [`CrosswordCSP`](aima/search/csp/examples/CrosswordCSP.cs) | [`NaryCspTest.cs`](aima.Tests/NaryCspTest.cs) |
| — | Kakuro | [`KakuroCSP`](aima/search/csp/examples/KakuroCSP.cs) | [`NaryCspTest.cs`](aima.Tests/NaryCspTest.cs) |
| 7.1 | [KB-AGENT](https://github.com/aimacode/aima-pseudocode/blob/master/md/KB-Agent.md) | [`KBAgent`](aima/logic/propositional/agent/KBAgent.cs) | [`PropositionalInferenceTest.cs`](aima.Tests/PropositionalInferenceTest.cs) |
| 7.10 | [TT-ENTAILS](https://github.com/aimacode/aima-pseudocode/blob/master/md/TT-Entails.md) | [`TTEntails`](aima/logic/propositional/inference/TTEntails.cs) | [`PropositionalInferenceTest.cs`](aima.Tests/PropositionalInferenceTest.cs) |
| 7.13 | [PL-RESOLUTION](https://github.com/aimacode/aima-pseudocode/blob/master/md/PL-Resolution.md) | [`PLResolution`](aima/logic/propositional/inference/PLResolution.cs) | [`PropositionalInferenceTest.cs`](aima.Tests/PropositionalInferenceTest.cs) |
| 7.15 | [PL-FC-ENTAILS?](https://github.com/aimacode/aima-pseudocode/blob/master/md/PL-FC-Entails.md) | [`PLFCEntails`](aima/logic/propositional/inference/PLFCEntails.cs) | [`PropositionalInferenceTest.cs`](aima.Tests/PropositionalInferenceTest.cs) |
| 7.17 | [DPLL-SATISFIABLE?](https://github.com/aimacode/aima-pseudocode/blob/master/md/DPLL-Satisfiable.md) | [`DPLL`](aima/logic/propositional/inference/DPLL.cs) | [`PropositionalInferenceTest.cs`](aima.Tests/PropositionalInferenceTest.cs) |
| 7.18 | [WALKSAT](https://github.com/aimacode/aima-pseudocode/blob/master/md/WalkSAT.md) | [`WalkSAT`](aima/logic/propositional/inference/WalkSAT.cs) | [`PropositionalInferenceTest.cs`](aima.Tests/PropositionalInferenceTest.cs) |
| 7.20 | [HYBRID-WUMPUS-AGENT](https://github.com/aimacode/aima-pseudocode/blob/master/md/Hybrid-Wumpus-Agent.md) | [`HybridWumpusAgent`](aima/environment/wumpusworld/HybridWumpusAgent.cs) | [`WumpusWorldTest.cs`](aima.Tests/WumpusWorldTest.cs) |
| 7.22 | [SATPLAN](https://github.com/aimacode/aima-pseudocode/blob/master/md/SATPlan.md) | [`SATPlan`](aima/logic/propositional/inference/SATPlan.cs) | [`PropositionalInferenceTest.cs`](aima.Tests/PropositionalInferenceTest.cs) |
| §7.5.2 | Convert-to-CNF | [`ConvertToCNF`](aima/logic/propositional/transformations/ConvertToCNF.cs) | [`PropositionalLogicTest.cs`](aima.Tests/PropositionalLogicTest.cs) |
| — | DPLL-Branching-Heuristics | [`BranchingHeuristics`](aima/logic/propositional/inference/BranchingHeuristic.cs) | [`SatSolverTest.cs`](aima.Tests/SatSolverTest.cs) |
| — | CDCL | [`CDCL`](aima/logic/propositional/inference/CDCL.cs) | [`SatSolverTest.cs`](aima.Tests/SatSolverTest.cs) |
| — | Restart-Strategies | [`RestartStrategies`](aima/logic/propositional/inference/RestartStrategy.cs) | [`SatSolverTest.cs`](aima.Tests/SatSolverTest.cs) |
| — | Map-Coloring-SAT | [`MapColoringSAT`](aima/logic/propositional/inference/MapColoringSAT.cs) | [`SatSolverTest.cs`](aima.Tests/SatSolverTest.cs) |
| 9.1 | [UNIFY](https://github.com/aimacode/aima-pseudocode/blob/master/md/Unify.md) | [`Unifier`](aima/logic/fol/Unifier.cs) | [`UnifyMMTest.cs`](aima.Tests/UnifyMMTest.cs) |
| 9.3 | [FOL-FC-ASK](https://github.com/aimacode/aima-pseudocode/blob/master/md/FOL-FC-Ask.md) | [`FOLFCAsk`](aima/logic/fol/inference/FOLFCAsk.cs) | [`FirstOrderLogicTest.cs`](aima.Tests/FirstOrderLogicTest.cs) |
| 9.6 | [FOL-BC-ASK](https://github.com/aimacode/aima-pseudocode/blob/master/md/FOL-BC-Ask.md) | [`FOLBCAsk`](aima/logic/fol/inference/FOLBCAsk.cs) | [`FirstOrderLogicTest.cs`](aima.Tests/FirstOrderLogicTest.cs) |
| 9.8 | [APPEND](https://github.com/aimacode/aima-pseudocode/blob/master/md/Append.md) | [`Append`](aima/logic/fol/inference/compiled/Append.cs) | [`CompiledAppendTest.cs`](aima.Tests/CompiledAppendTest.cs) |
| §9.1 | Subst | [`SubstVisitor`](aima/logic/fol/SubstVisitor.cs) | [`FirstOrderLogicTest.cs`](aima.Tests/FirstOrderLogicTest.cs) |
| §9.5.1 | Convert-to-CNF-FOL | [`CNFConverter`](aima/logic/fol/CNFConverter.cs) | [`FirstOrderLogicTest.cs`](aima.Tests/FirstOrderLogicTest.cs) |
| §9.5.2 | FOL-Resolution | [`FOLTFMResolution`](aima/logic/fol/inference/FOLTFMResolution.cs) | [`FOLResolutionExtrasTest.cs`](aima.Tests/FOLResolutionExtrasTest.cs) |
| §9.5.5 | Demodulation | [`Demodulation`](aima/logic/fol/inference/Demodulation.cs) | [`FOLResolutionExtrasTest.cs`](aima.Tests/FOLResolutionExtrasTest.cs) |
| §9.5.5 | Paramodulation | [`Paramodulation`](aima/logic/fol/inference/Paramodulation.cs) | [`FOLResolutionExtrasTest.cs`](aima.Tests/FOLResolutionExtrasTest.cs) |
| §9.5.6 | Subsumption | [`SubsumptionElimination`](aima/logic/fol/SubsumptionElimination.cs) | [`FirstOrderLogicTest.cs`](aima.Tests/FirstOrderLogicTest.cs) |
| — | Unify-MM | [`MartelliMontanariUnifier`](aima/logic/fol/MartelliMontanariUnifier.cs) | [`UnifyMMTest.cs`](aima.Tests/UnifyMMTest.cs) |
| 11.1 | [AIR-CARGO-TRANSPORT-PROBLEM](https://github.com/aimacode/aima-pseudocode/blob/master/md/Air-Cargo-Transport-Problem.md) | [`airCargoTransportProblem`](aima/logic/planning/PlanningProblemFactory.cs) | [`StateSpacePlanningTest.cs`](aima.Tests/StateSpacePlanningTest.cs) |
| 11.2 | [SPARE-TIRE-PROBLEM](https://github.com/aimacode/aima-pseudocode/blob/master/md/Spare-Tire-Problem.md) | [`spareTireProblem`](aima/logic/planning/PlanningProblemFactory.cs) | [`StateSpacePlanningTest.cs`](aima.Tests/StateSpacePlanningTest.cs) |
| 11.4 | [BLOCKS-WORLD](https://github.com/aimacode/aima-pseudocode/blob/master/md/Blocks-World.md) | [`blocksWorldProblem`](aima/logic/planning/PlanningProblemFactory.cs) | [`StateSpacePlanningTest.cs`](aima.Tests/StateSpacePlanningTest.cs) |
| 11.7 | [REFINEMENT-HIGH-LEVEL-ACTIONS](https://github.com/aimacode/aima-pseudocode/blob/master/md/Refinement-High-Level-Actions.md) | [`HighLevelAction`](aima/logic/planning/hierarchicalsearch/HighLevelAction.cs) | [`PlanningTest.cs`](aima.Tests/PlanningTest.cs) |
| 11.8 | [HIERARCHICAL-SEARCH](https://github.com/aimacode/aima-pseudocode/blob/master/md/Hierarchical-Search.md) | [`HierarchicalSearchAlgorithm`](aima/logic/planning/hierarchicalsearch/HierarchicalSearchAlgorithm.cs) | [`PlanningTest.cs`](aima.Tests/PlanningTest.cs) |
| 11.11 | [ANGELIC-SEARCH](https://github.com/aimacode/aima-pseudocode/blob/master/md/Angelic-Search.md) | [`AngelicSearchAlgorithm`](aima/logic/planning/hierarchicalsearch/AngelicSearchAlgorithm.cs) | [`PlanningTest.cs`](aima.Tests/PlanningTest.cs) |
| 11.13 | [JOB-SHOP-SCHEDULING-PROBLEM](https://github.com/aimacode/aima-pseudocode/blob/master/md/Job-Shop-Scheduling-Problem.md) | [`JobShopSchedulingProblem`](aima/logic/planning/scheduling/JobShopSchedulingProblem.cs) | [`PlanningTest.cs`](aima.Tests/PlanningTest.cs) |
| 10.7 (3e) | [HAVE-CAKE-AND-EAT-CAKE-TOO-PROBLEM](https://github.com/aimacode/aima-pseudocode/blob/master/md/Have-Cake-And-Eat-Cake-Too.md) | [`haveCakeAndEatCakeTooProblem`](aima/logic/planning/PlanningProblemFactory.cs) | [`GraphPlanTest.cs`](aima.Tests/GraphPlanTest.cs) |
| 10.9 (3e) | [GRAPHPLAN](https://github.com/aimacode/aima-pseudocode/blob/master/md/GraphPlan.md) | [`GraphPlan`](aima/logic/planning/GraphPlan.cs) | [`GraphPlanTest.cs`](aima.Tests/GraphPlanTest.cs) |
| §11.1.3 | Three-Block-Tower | [`threeBlockTowerProblem`](aima/logic/planning/PlanningProblemFactory.cs) | [`StateSpacePlanningTest.cs`](aima.Tests/StateSpacePlanningTest.cs) |
| §11.2.1 | Forward-State-Space-Search | [`ForwardPlan`](aima/logic/planning/ForwardPlan.cs) | [`StateSpacePlanningTest.cs`](aima.Tests/StateSpacePlanningTest.cs) |
| §11.2.2 | Backward-State-Space-Search | [`BackwardPlan`](aima/logic/planning/BackwardPlan.cs) | [`StateSpacePlanningTest.cs`](aima.Tests/StateSpacePlanningTest.cs) |
| §11.2.4 | Partial-Order-Planner | [`PartialOrderPlanner`](aima/logic/planning/PartialOrderPlanner.cs) | [`PartialOrderPlannerTest.cs`](aima.Tests/PartialOrderPlannerTest.cs) |
| §11.3 | Planning-Heuristics | [`MaxLevelHeuristic`](aima/logic/planning/MaxLevelHeuristic.cs) | [`StateSpacePlanningTest.cs`](aima.Tests/StateSpacePlanningTest.cs) |
| §11 | Planning-Graph | [`PlanningGraph`](aima/logic/planning/PlanningGraph.cs) | [`GraphPlanTest.cs`](aima.Tests/GraphPlanTest.cs) |
| — | SATPlan-Planning | [`SATPlanner`](aima/logic/planning/SATPlanner.cs) | [`StateSpacePlanningTest.cs`](aima.Tests/StateSpacePlanningTest.cs) |
| — | CSPlan | [`CSPlan`](aima/logic/planning/CSPlan.cs) | [`CSPlanTest.cs`](aima.Tests/CSPlanTest.cs) |
| — | Linearize | [`Linearize`](aima/logic/planning/Linearize.cs) | [`GraphPlanTest.cs`](aima.Tests/GraphPlanTest.cs) |
| 12.1 | [DT-AGENT](https://github.com/aimacode/aima-pseudocode/blob/master/md/DT-Agent.md) | [`DTAgent`](aima/agent/DTAgent.cs) | [`DTAgentTest.cs`](aima.Tests/DTAgentTest.cs) |
| §12.3 | Enumerate-Joint-Ask | [`FullJointDistribution`](aima/probability/full/FullJointDistribution.cs) | [`FullJointDistributionTest.cs`](aima.Tests/FullJointDistributionTest.cs) |
| 13.11 | [ENUMERATION-ASK](https://github.com/aimacode/aima-pseudocode/blob/master/md/Enumeration-Ask.md) | [`EnumerationAsk`](aima/probability/bayes/exact/EnumerationAsk.cs) | [`BayesInferenceTest.cs`](aima.Tests/BayesInferenceTest.cs) |
| 13.13 | [ELIMINATION-ASK](https://github.com/aimacode/aima-pseudocode/blob/master/md/Elimination-Ask.md) | [`EliminationAsk`](aima/probability/bayes/exact/EliminationAsk.cs) | [`BayesInferenceTest.cs`](aima.Tests/BayesInferenceTest.cs) |
| 13.16 | [PRIOR-SAMPLE](https://github.com/aimacode/aima-pseudocode/blob/master/md/Prior-Sample.md) | [`PriorSample`](aima/probability/bayes/approx/PriorSample.cs) | [`BayesInferenceTest.cs`](aima.Tests/BayesInferenceTest.cs) |
| 13.17 | [REJECTION-SAMPLING](https://github.com/aimacode/aima-pseudocode/blob/master/md/Rejection-Sampling.md) | [`RejectionSampling`](aima/probability/bayes/approx/RejectionSampling.cs) | [`BayesInferenceTest.cs`](aima.Tests/BayesInferenceTest.cs) |
| 13.18 | [LIKELIHOOD-WEIGHTING](https://github.com/aimacode/aima-pseudocode/blob/master/md/Likelihood-Weighting.md) | [`LikelihoodWeighting`](aima/probability/bayes/approx/LikelihoodWeighting.cs) | [`BayesInferenceTest.cs`](aima.Tests/BayesInferenceTest.cs) |
| 13.20 | [GIBBS-ASK](https://github.com/aimacode/aima-pseudocode/blob/master/md/Gibbs-Ask.md) | [`GibbsAsk`](aima/probability/bayes/approx/GibbsAsk.cs) | [`BayesInferenceTest.cs`](aima.Tests/BayesInferenceTest.cs) |
| §13.2.3 | Hybrid-Bayesian-Network | [`ContinuousBayesNode`](aima/probability/bayes/hybrid/ContinuousBayesNode.cs) | [`HybridAndDiscreteBayesNetTest.cs`](aima.Tests/HybridAndDiscreteBayesNetTest.cs) |
| — | Read-BIF | [`BIFReader`](aima/probability/bayes/BIFReader.cs) | [`HybridAndDiscreteBayesNetTest.cs`](aima.Tests/HybridAndDiscreteBayesNetTest.cs) |
| 14.4 | [FORWARD-BACKWARD](https://github.com/aimacode/aima-pseudocode/blob/master/md/Forward-Backward.md) | [`HMMForwardBackward`](aima/probability/hmm/exact/HMMForwardBackward.cs) | [`TemporalInferenceTest.cs`](aima.Tests/TemporalInferenceTest.cs) |
| 14.6 | [FIXED-LAG-SMOOTHING](https://github.com/aimacode/aima-pseudocode/blob/master/md/Fixed-Lag-Smoothing.md) | [`FixedLagSmoothing`](aima/probability/hmm/exact/FixedLagSmoothing.cs) | [`TemporalInferenceTest.cs`](aima.Tests/TemporalInferenceTest.cs) |
| 14.17 | [PARTICLE-FILTERING](https://github.com/aimacode/aima-pseudocode/blob/master/md/Particle-Filtering.md) | [`ParticleFiltering`](aima/probability/bayes/approx/ParticleFiltering.cs) | [`TemporalInferenceTest.cs`](aima.Tests/TemporalInferenceTest.cs) |
| §14.2.3 | Viterbi | [`Viterbi`](aima/probability/hmm/exact/Viterbi.cs) | [`TemporalModelsTest.cs`](aima.Tests/TemporalModelsTest.cs) |
| §14.4 | Kalman-Filter | [`KalmanFilter`](aima/probability/kalman/KalmanFilter.cs) | [`TemporalModelsTest.cs`](aima.Tests/TemporalModelsTest.cs) |
| §14.5.3 | DBN-Unrolling | [`DBNUnrolling`](aima/probability/bayes/exact/DBNUnrolling.cs) | [`TemporalModelsTest.cs`](aima.Tests/TemporalModelsTest.cs) |
| 15.5 | [OUPM](https://github.com/aimacode/aima-pseudocode/blob/master/md/oupm.md) | [`CitationWorld`](aima/probability/programming/CitationWorld.cs) | [`ProbabilisticProgrammingTest.cs`](aima.Tests/ProbabilisticProgrammingTest.cs) |
| 15.6 | [NET-VISA](https://github.com/aimacode/aima-pseudocode/blob/master/md/net-visa.md) | [`SeismicWorld`](aima/probability/programming/SeismicWorld.cs) | [`ProbabilisticProgrammingTest.cs`](aima.Tests/ProbabilisticProgrammingTest.cs) |
| 15.9 | [RADAR](https://github.com/aimacode/aima-pseudocode/blob/master/md/radar.md) | [`RadarWorld`](aima/probability/programming/RadarWorld.cs) | [`ProbabilisticProgrammingTest.cs`](aima.Tests/ProbabilisticProgrammingTest.cs) |
| 15.11 | [GENERATE-IMAGE](https://github.com/aimacode/aima-pseudocode/blob/master/md/generate-image.md) | [`GenerateImage`](aima/probability/programming/GenerateImage.cs) | [`ProbabilisticProgrammingTest.cs`](aima.Tests/ProbabilisticProgrammingTest.cs) |
| 15.15 | [GENERATE-MARKOV-LETTERS](https://github.com/aimacode/aima-pseudocode/blob/master/md/generate-markov-letters.md) | [`GenerateMarkovLetters`](aima/probability/programming/GenerateMarkovLetters.cs) | [`ProbabilisticProgrammingTest.cs`](aima.Tests/ProbabilisticProgrammingTest.cs) |
| 16.9 | [INFORMATION-GATHERING-AGENT](https://github.com/aimacode/aima-pseudocode/blob/master/md/Information-Gathering-Agent.md) | [`InformationGatheringAgent`](aima/probability/InformationGatheringAgent.cs) | [`InformationGatheringAgentTest.cs`](aima.Tests/InformationGatheringAgentTest.cs) |
| §16.5 | Decision-Network | [`DecisionNetwork`](aima/probability/DecisionNetwork.cs) | [`InformationGatheringAgentTest.cs`](aima.Tests/InformationGatheringAgentTest.cs) |
| 17.6 | [VALUE-ITERATION](https://github.com/aimacode/aima-pseudocode/blob/master/md/Value-Iteration.md) | [`ValueIteration`](aima/probability/mdp/search/ValueIteration.cs) | [`MarkovDecisionProcessTest.cs`](aima.Tests/MarkovDecisionProcessTest.cs) |
| 17.9 | [POLICY-ITERATION](https://github.com/aimacode/aima-pseudocode/blob/master/md/Policy-Iteration.md) | [`PolicyIteration`](aima/probability/mdp/search/PolicyIteration.cs) | [`MarkovDecisionProcessTest.cs`](aima.Tests/MarkovDecisionProcessTest.cs) |
| 17.16 | [POMDP-VALUE-ITERATION](https://github.com/aimacode/aima-pseudocode/blob/master/md/POMDP-Value-Iteration.md) | [`POMDPValueIteration`](aima/probability/mdp/search/POMDPValueIteration.cs) | [`MarkovDecisionProcessTest.cs`](aima.Tests/MarkovDecisionProcessTest.cs) |
| §17.1 | Sequential-Decision-Environment | [`CellWorldFactory`](aima/environment/cellworld/CellWorldFactory.cs) | [`MarkovDecisionProcessTest.cs`](aima.Tests/MarkovDecisionProcessTest.cs) |
| §17.2.2 | Policy-Evaluation | [`ModifiedPolicyEvaluation`](aima/probability/mdp/impl/ModifiedPolicyEvaluation.cs) | [`MarkovDecisionProcessTest.cs`](aima.Tests/MarkovDecisionProcessTest.cs) |
| §17.5.2 | Dynamic-Decision-Network | [`DynamicDecisionNetwork`](aima/probability/mdp/search/DynamicDecisionNetwork.cs) | [`DynamicDecisionNetworkTest.cs`](aima.Tests/DynamicDecisionNetworkTest.cs) |
| 18.1 | [DOUBLES-TENNIS-PROBLEM](https://github.com/aimacode/aima-pseudocode/blob/master/md/Doubles-Tennis-Problem.md) | [`doublesTennisProblem`](aima/logic/planning/PlanningProblemFactory.cs) | [`MultiagentPlanningTest.cs`](aima.Tests/MultiagentPlanningTest.cs) |
| §18.2.1 | Dominant-Strategy | [`dominantStrategy`](aima/gametheory/NormalFormGame.cs) | [`GameTheoryTest.cs`](aima.Tests/GameTheoryTest.cs) |
| §18.2.1 | Iterated-Dominance | [`iteratedDominance`](aima/gametheory/NormalFormGame.cs) | [`GameTheoryTest.cs`](aima.Tests/GameTheoryTest.cs) |
| §18.2.1 | Pure-Nash-Equilibria | [`pureNashEquilibria`](aima/gametheory/NormalFormGame.cs) | [`GameTheoryTest.cs`](aima.Tests/GameTheoryTest.cs) |
| §18.2.1 | Zero-Sum-Game | [`solveZeroSumGame`](aima/gametheory/NormalFormGame.cs) | [`GameTheoryTest.cs`](aima.Tests/GameTheoryTest.cs) |
| §18.3.2 | Shapley-Value | [`shapleyValue`](aima/gametheory/CooperativeGame.cs) | [`GameTheoryTest.cs`](aima.Tests/GameTheoryTest.cs) |
| §18.3.2 | Core | [`isInCore`](aima/gametheory/CooperativeGame.cs) | [`GameTheoryTest.cs`](aima.Tests/GameTheoryTest.cs) |
| §18.4.1 | Contract-Net-Protocol | [`contractNet`](aima/gametheory/Mechanisms.cs) | [`GameTheoryTest.cs`](aima.Tests/GameTheoryTest.cs) |
| §18.4.2 | Vickrey-Auction | [`vickreyAuction`](aima/gametheory/Mechanisms.cs) | [`GameTheoryTest.cs`](aima.Tests/GameTheoryTest.cs) |
| §18.4.3 | Voting | [`SocialChoice`](aima/gametheory/SocialChoice.cs) | [`GameTheoryTest.cs`](aima.Tests/GameTheoryTest.cs) |
| §18.4.4 | Alternating-Offers-Bargaining | [`alternatingOffersBargaining`](aima/gametheory/Mechanisms.cs) | [`GameTheoryTest.cs`](aima.Tests/GameTheoryTest.cs) |
| 19.5 | [LEARN-DECISION-TREE](https://github.com/aimacode/aima-pseudocode/blob/master/md/Decision-Tree-Learning.md) | [`DecisionTreeLearner`](aima/learning/learners/DecisionTreeLearner.cs) | [`LearningTest.cs`](aima.Tests/LearningTest.cs) |
| 19.8 | [MODEL-SELECTION](https://github.com/aimacode/aima-pseudocode/blob/master/md/Model-Selection.md) | [`CrossValidation`](aima/learning/inductive/CrossValidation.cs) | [`LearningTest.cs`](aima.Tests/LearningTest.cs) |
| 19.11 | [DECISION-LIST-LEARNING](https://github.com/aimacode/aima-pseudocode/blob/master/md/Decision-List-Learning.md) | [`DecisionListLearner`](aima/learning/learners/DecisionListLearner.cs) | [`LearningTest.cs`](aima.Tests/LearningTest.cs) |
| 19.25 | [ADABOOST](https://github.com/aimacode/aima-pseudocode/blob/master/md/AdaBoost.md) | [`AdaBoostLearner`](aima/learning/learners/AdaBoostLearner.cs) | [`LearningTest.cs`](aima.Tests/LearningTest.cs) |
| 19.2 (3e) | [CURRENT-BEST-LEARNING](https://github.com/aimacode/aima-pseudocode/blob/master/md/Current-Best-Learning.md) | [`CurrentBestLearning`](aima/learning/knowledge/CurrentBestLearning.cs) | [`KnowledgeInLearningTest.cs`](aima.Tests/KnowledgeInLearningTest.cs) |
| 19.3 (3e) | [VERSION-SPACE-LEARNING](https://github.com/aimacode/aima-pseudocode/blob/master/md/Version-Space-Learning.md) | [`VersionSpaceLearning`](aima/learning/knowledge/VersionSpaceLearning.cs) | [`KnowledgeInLearningTest.cs`](aima.Tests/KnowledgeInLearningTest.cs) |
| 19.8 (3e) | [MINIMAL-CONSISTENT-DET](https://github.com/aimacode/aima-pseudocode/blob/master/md/Minimal-Consistent-Det.md) | [`MinimalConsistentDet`](aima/learning/knowledge/VersionSpaceLearning.cs) | [`KnowledgeInLearningTest.cs`](aima.Tests/KnowledgeInLearningTest.cs) |
| 19.12 (3e) | [FOIL](https://github.com/aimacode/aima-pseudocode/blob/master/md/Foil.md) | [`FOILContainer`](aima/learning/knowledge/FOIL.cs) | [`KnowledgeInLearningTest.cs`](aima.Tests/KnowledgeInLearningTest.cs) |
| §19.2.1 | Restaurant-Data | [`getRestaurantDataSet`](aima/learning/framework/DataSetFactory.cs) | [`LearningTest.cs`](aima.Tests/LearningTest.cs) |
| §19.6.1 | Linear-Regression | [`LinearRegression`](aima/learning/numeric/LinearRegression.cs) | [`LearningFromExamplesTest.cs`](aima.Tests/LearningFromExamplesTest.cs) |
| §19.6.4 | Perceptron-Learning | [`PerceptronLearner`](aima/learning/neural/NeuralNetworkLearner.cs) | [`LearningFromExamplesTest.cs`](aima.Tests/LearningFromExamplesTest.cs) |
| §19.6.5 | Logistic-Regression | [`LogisticRegression`](aima/learning/numeric/LinearRegression.cs) | [`LearningFromExamplesTest.cs`](aima.Tests/LearningFromExamplesTest.cs) |
| §19.7.1 | K-Nearest-Neighbors | [`KNearestNeighborsLearner`](aima/learning/numeric/KNearestNeighborsLearner.cs) | [`LearningFromExamplesTest.cs`](aima.Tests/LearningFromExamplesTest.cs) |
| §19.7.5 | Support-Vector-Machine | [`SVC`](aima/learning/numeric/SupportVectorMachine.cs) | [`LearningFromExamplesTest.cs`](aima.Tests/LearningFromExamplesTest.cs) |
| §19.8 | Ensemble-Learning | [`EnsembleLearner`](aima/learning/learners/EnsembleLearner.cs) | [`LearningFromExamplesTest.cs`](aima.Tests/LearningFromExamplesTest.cs) |
| §19.8.2 | [Random-Forest](https://github.com/aimacode/aima-pseudocode/blob/master/md/Random-Forest.md) | [`RandomForestLearner`](aima/learning/learners/EnsembleLearner.cs) | [`LearningFromExamplesTest.cs`](aima.Tests/LearningFromExamplesTest.cs) |
| §19.8.6 | Weighted-Majority | [`weightedMajority`](aima/learning/learners/AdaBoostLearner.cs) | [`LearningFromExamplesTest.cs`](aima.Tests/LearningFromExamplesTest.cs) |
| §19 | Learning-Curve | [`LearningCurve`](aima/learning/inductive/LearningCurve.cs) | [`LearningFromExamplesTest.cs`](aima.Tests/LearningFromExamplesTest.cs) |
| — | Support-Vector-Regression | [`SVR`](aima/learning/numeric/SupportVectorMachine.cs) | [`LearningFromExamplesTest.cs`](aima.Tests/LearningFromExamplesTest.cs) |
| — | Weighted-Replicate | [`ReplicatedWeightedLearner`](aima/learning/learners/EnsembleLearner.cs) | [`LearningFromExamplesTest.cs`](aima.Tests/LearningFromExamplesTest.cs) |
| §20.2.2 | Naive-Bayes | [`NaiveBayesLearner`](aima/learning/learners/NaiveBayesLearner.cs) | [`LearningProbabilisticModelsTest.cs`](aima.Tests/LearningProbabilisticModelsTest.cs) |
| §20.3.1 | EM-Gaussian-Mixture | [`GaussianMixtureEM`](aima/learning/unsupervised/GaussianMixtureEM.cs) | [`LearningProbabilisticModelsTest.cs`](aima.Tests/LearningProbabilisticModelsTest.cs) |
| §20.3.2 | EM-Bayes-Net-Hidden-Variable | [`NaiveBayesEM`](aima/learning/unsupervised/GaussianMixtureEM.cs) | [`LearningProbabilisticModelsTest.cs`](aima.Tests/LearningProbabilisticModelsTest.cs) |
| §20.3.3 | Baum-Welch | [`BaumWelch`](aima/probability/hmm/learning/BaumWelch.cs) | [`LearningProbabilisticModelsTest.cs`](aima.Tests/LearningProbabilisticModelsTest.cs) |
| — | Gaussian-Naive-Bayes | [`GaussianNaiveBayesLearner`](aima/learning/numeric/GaussianNaiveBayesLearner.cs) | [`LearningProbabilisticModelsTest.cs`](aima.Tests/LearningProbabilisticModelsTest.cs) |
| 18.24 (3e) | [BACK-PROP-LEARNING](https://github.com/aimacode/aima-pseudocode/blob/master/md/Back-Prop-Learning.md) | [`NeuralNetworkLearner`](aima/learning/neural/NeuralNetworkLearner.cs) | [`LearningFromExamplesTest.cs`](aima.Tests/LearningFromExamplesTest.cs) |
| §21.1 | Dense-Network | [`DenseNetwork`](aima/learning/deep/DenseNetwork.cs) | [`DeepLearningTest.cs`](aima.Tests/DeepLearningTest.cs) |
| §21.3 | Convolution-Pooling-Batch-Normalization | [`ConvLayer1D`](aima/learning/deep/Layers.cs) | [`DeepLearningTest.cs`](aima.Tests/DeepLearningTest.cs) |
| §21.4 | Stochastic-Gradient-Descent | [`StochasticGradientDescent`](aima/learning/deep/DenseNetwork.cs) | [`DeepLearningTest.cs`](aima.Tests/DeepLearningTest.cs) |
| §21.4 | [Adam-Optimizer](https://github.com/aimacode/aima-pseudocode/blob/master/md/Adam-Optimizer.md) | [`Adam`](aima/learning/deep/DenseNetwork.cs) | [`DeepLearningTest.cs`](aima.Tests/DeepLearningTest.cs) |
| §21.6 | Recurrent-Neural-Network | [`SimpleRNN`](aima/learning/deep/RecurrentNetwork.cs), [`SimpleRNNLearner`](aima/learning/deep/RecurrentNetwork.cs) | [`DeepLearningTest.cs`](aima.Tests/DeepLearningTest.cs) |
| §21.7.1 | Autoencoder | [`AutoencoderLearner`](aima/learning/deep/Autoencoder.cs) | [`DeepLearningTest.cs`](aima.Tests/DeepLearningTest.cs) |
| 22.2 | [PASSIVE-ADP-AGENT](https://github.com/aimacode/aima-pseudocode/blob/master/md/Passive-ADP-Agent.md) | [`PassiveADPAgent`](aima/learning/reinforcement/agent/PassiveADPAgent.cs) | [`ReinforcementLearningTest.cs`](aima.Tests/ReinforcementLearningTest.cs) |
| 22.4 | [PASSIVE-TD-AGENT](https://github.com/aimacode/aima-pseudocode/blob/master/md/Passive-TD-Agent.md) | [`PassiveTDAgent`](aima/learning/reinforcement/agent/PassiveTDAgent.cs) | [`ReinforcementLearningTest.cs`](aima.Tests/ReinforcementLearningTest.cs) |
| 22.8 | [Q-LEARNING-AGENT](https://github.com/aimacode/aima-pseudocode/blob/master/md/Q-Learning-Agent.md) | [`QLearningAgent`](aima/learning/reinforcement/agent/QLearningAgent.cs) | [`ReinforcementLearningTest.cs`](aima.Tests/ReinforcementLearningTest.cs) |
| §22.2.1 | Direct-Utility-Estimation | [`PassiveDUEAgent`](aima/learning/reinforcement/agent/PassiveDUEAgent.cs) | [`ReinforcementLearningExtrasTest.cs`](aima.Tests/ReinforcementLearningExtrasTest.cs) |
| §22.3.1 | Exploratory-ADP-Agent | [`ExploratoryADPAgent`](aima/learning/reinforcement/agent/ExploratoryADPAgent.cs) | [`ReinforcementLearningExtrasTest.cs`](aima.Tests/ReinforcementLearningExtrasTest.cs) |
| §22.3.3 | SARSA-Agent | [`SARSAAgent`](aima/learning/reinforcement/agent/SARSAAgent.cs) | [`ReinforcementLearningExtrasTest.cs`](aima.Tests/ReinforcementLearningExtrasTest.cs) |
| 23.5 | [CYK-PARSE](https://github.com/aimacode/aima-pseudocode/blob/master/md/CYK-Parse.md) | [`CYK`](aima/nlp/parsing/CYK.cs) | [`NLPTest.cs`](aima.Tests/NLPTest.cs) |
| 23.8 | [SENTENCE-TREE](https://github.com/aimacode/aima-pseudocode/blob/master/md/Sentence-Tree.md) | [`Treebank`](aima/nlp/parsing/Treebank.cs) | [`NLPTest.cs`](aima.Tests/NLPTest.cs) |
| 22.1 (3e) | [HITS](https://github.com/aimacode/aima-pseudocode/blob/master/md/Hits.md) | [`HITS`](aima/nlp/hits/HITS.cs) | [`NaturalLanguageTest.cs`](aima.Tests/NaturalLanguageTest.cs) |
| §23.1 | Viterbi-Segmentation | [`ViterbiSegmentation`](aima/nlp/text/TextModels.cs) | [`NaturalLanguageTest.cs`](aima.Tests/NaturalLanguageTest.cs) |
| §23.1.2 | N-Gram-Models | [`NgramWordModel`](aima/nlp/text/TextModels.cs) | [`NaturalLanguageTest.cs`](aima.Tests/NaturalLanguageTest.cs) |
| §23.1.3 | N-Gram-Char-Model | [`NgramCharModel`](aima/nlp/text/TextModels.cs) | [`NaturalLanguageTest.cs`](aima.Tests/NaturalLanguageTest.cs) |
| §23.3 | Chart-Parse | [`Chart`](aima/nlp/parsing/Chart.cs) | [`NaturalLanguageTest.cs`](aima.Tests/NaturalLanguageTest.cs) |
| §23.3 | Parsing-As-Search | [`TextParsing`](aima/nlp/parsing/TextParsing.cs) | [`NaturalLanguageTest.cs`](aima.Tests/NaturalLanguageTest.cs) |
| §23 | IR-System | [`IRSystem`](aima/nlp/text/IRSystem.cs) | [`NaturalLanguageTest.cs`](aima.Tests/NaturalLanguageTest.cs) |
| — | Shift-Decoder | [`ShiftDecoder`](aima/nlp/text/Ciphers.cs) | [`NaturalLanguageTest.cs`](aima.Tests/NaturalLanguageTest.cs) |
| — | Permutation-Decoder | [`PermutationDecoder`](aima/nlp/text/Ciphers.cs) | [`NaturalLanguageTest.cs`](aima.Tests/NaturalLanguageTest.cs) |
| §25.3.1 | Edge-Detection | [`ImageProcessing`](aima/perception/ImageProcessing.cs) | [`PerceptionTest.cs`](aima.Tests/PerceptionTest.cs) |
| §25.3.3 | Optical-Flow | [`sumSquaredDifference`](aima/perception/ImageProcessing.cs) | [`PerceptionTest.cs`](aima.Tests/PerceptionTest.cs) |
| §25.3.4 | Segmentation | [`Segmentation`](aima/perception/Segmentation.cs) | [`PerceptionTest.cs`](aima.Tests/PerceptionTest.cs) |
| §25.5 | ROI-Pooling | [`poolRois`](aima/perception/Segmentation.cs) | [`PerceptionTest.cs`](aima.Tests/PerceptionTest.cs) |
| §25 | Histogram-Of-Oriented-Gradients | [`hog`](aima/perception/ImageProcessing.cs) | [`PerceptionTest.cs`](aima.Tests/PerceptionTest.cs) |
| 26.6 | [MONTE-CARLO-LOCALIZATION](https://github.com/aimacode/aima-pseudocode/blob/master/md/Monte-Carlo-Localization.md) | [`MonteCarloLocalization`](aima/robotics/MonteCarloLocalization.cs) | [`MonteCarloLocalizationTest.cs`](aima.Tests/MonteCarloLocalizationTest.cs) |
| 29.1 (3e) | [POWERS-OF-2](https://github.com/aimacode/aima-pseudocode/blob/master/md/Powers-Of-2.md) | [`PowersOfTwo`](aima/util/PowersOfTwo.cs) | [`SearchExtrasTest.cs`](aima.Tests/SearchExtrasTest.cs) |

### Data structures

| Figure | Name (in 4th edition) | Code | Tests |
|:------:|:----------------------|:-----|:------|
| §2 | Agent | [`Agent`](aima/agent/Agent.cs) | [`AgentsExtrasTest.cs`](aima.Tests/AgentsExtrasTest.cs) |
| §2 | Environment | [`Environment`](aima/agent/Environment.cs) | [`AgentsExtrasTest.cs`](aima.Tests/AgentsExtrasTest.cs) |
| §2 | XY-Environment | [`XYEnvironment`](aima/environment/xyenv/XYEnvironment.cs) | [`AgentsExtrasTest.cs`](aima.Tests/AgentsExtrasTest.cs) |
| §2 | Vacuum-World | [`VacuumEnvironment`](aima/environment/vacuum/VacuumEnvironment.cs) | [`AndOrSearchTest.cs`](aima.Tests/AndOrSearchTest.cs) |
| §3 | Problem | [`Problem`](aima/search/framework/problem/Problem.cs) | [`UninformedSearchTest.cs`](aima.Tests/UninformedSearchTest.cs) |
| §3 | Node | [`Node`](aima/search/framework/Node.cs) | [`UninformedSearchTest.cs`](aima.Tests/UninformedSearchTest.cs) |
| §3 | Queue | [`QueueFactory`](aima/search/framework/QueueFactory.cs) | [`SearchExtrasTest.cs`](aima.Tests/SearchExtrasTest.cs) |
| §5 | Stochastic-Game | [`StochasticGame`](aima/search/adversarial/StochasticGame.cs) | [`GamesExtrasTest.cs`](aima.Tests/GamesExtrasTest.cs) |
| §5 | Game | [`Game`](aima/search/adversarial/Game.cs) | [`TestSearches.cs`](aima.Tests/adversarial/TestSearches.cs) |
| §6 | CSP | [`CSP`](aima/search/csp/CSP.cs) | [`CspTest.cs`](aima.Tests/CspTest.cs) |
| §7 | Wumpus-World | [`WumpusEnvironment`](aima/environment/wumpusworld/WumpusEnvironment.cs) | [`WumpusWorldTest.cs`](aima.Tests/WumpusWorldTest.cs) |
| §7 | KB | [`KnowledgeBase`](aima/logic/propositional/kb/KnowledgeBase.cs) | [`PropositionalInferenceTest.cs`](aima.Tests/PropositionalInferenceTest.cs) |
| §7 | Propositional-Logic-Sentence | [`Sentence`](aima/logic/propositional/parsing/ast/Sentence.cs) | [`PropositionalLogicTest.cs`](aima.Tests/PropositionalLogicTest.cs) |
| §11 | Planning-Problem | [`PlanningProblem`](aima/logic/planning/PlanningProblem.cs) | [`StateSpacePlanningTest.cs`](aima.Tests/StateSpacePlanningTest.cs) |
| §12 | Probability-Distribution | [`ProbabilityTable`](aima/probability/util/ProbabilityTable.cs) | [`TemporalInferenceTest.cs`](aima.Tests/TemporalInferenceTest.cs) |
| §13 | Bayesian-Network | [`BayesNet`](aima/probability/bayes/impl/BayesNet.cs) | [`BayesInferenceTest.cs`](aima.Tests/BayesInferenceTest.cs) |
| §14 | Hidden-Markov-Model | [`HMM`](aima/probability/hmm/impl/HMM.cs) | [`TemporalInferenceTest.cs`](aima.Tests/TemporalInferenceTest.cs) |
| §14 | Dynamic-Bayesian-Network | [`DynamicBayesNet`](aima/probability/bayes/impl/DynamicBayesNet.cs) | [`TemporalInferenceTest.cs`](aima.Tests/TemporalInferenceTest.cs) |
| §17 | Markov-Decision-Process | [`MDP`](aima/probability/mdp/impl/MDP.cs) | [`MarkovDecisionProcessTest.cs`](aima.Tests/MarkovDecisionProcessTest.cs) |
| §19 | Data-Set | [`DataSet`](aima/learning/framework/DataSet.cs) | [`LearningTest.cs`](aima.Tests/LearningTest.cs) |
| §20 | Counting-Probability-Distribution | [`CountingProbDist`](aima/probability/util/CountingProbDist.cs) | [`LearningProbabilisticModelsTest.cs`](aima.Tests/LearningProbabilisticModelsTest.cs) |
| §23 | Grammar | [`Grammar`](aima/nlp/parsing/Grammar.cs) | [`NaturalLanguageTest.cs`](aima.Tests/NaturalLanguageTest.cs) |
| §23 | Probabilistic-Grammar | [`ProbGrammar`](aima/nlp/parsing/Grammar.cs) | [`NaturalLanguageTest.cs`](aima.Tests/NaturalLanguageTest.cs) |

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). In short: every change comes with its tests, `dotnet test aima.Tests/aima.Tests.csproj` must pass, and each pull request makes one change.

## Authors

In order of the lines they wrote in the current files: [Donato Meoli](https://github.com/dmeoli), [Shobhit Lamba](https://github.com/ShobhitLamba), [Federico Stella](https://github.com/ilceltico), [manu4rhyme](https://github.com/manu4rhyme); see also [all the contributors](https://github.com/aimacode/aima-csharp/graphs/contributors).

## Other aimacode projects

[`aima-python`](https://github.com/aimacode/aima-python) · [`aima-java`](https://github.com/aimacode/aima-java) · [`aima-scala`](https://github.com/aimacode/aima-scala) · [`aima-julia`](https://github.com/aimacode/aima-julia) · [`aima-lisp`](https://github.com/aimacode/aima-lisp) · [`aima-javascript`](https://github.com/aimacode/aima-javascript) · [`aima-pseudocode`](https://github.com/aimacode/aima-pseudocode) · [`aima-exercises`](https://github.com/aimacode/aima-exercises) · [`aima-data`](https://github.com/aimacode/aima-data) · [`aima-glossary`](https://github.com/aimacode/aima-glossary)
