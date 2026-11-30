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

One row per algorithm: the figure is that of the pseudocode in the 4th edition, as listed in [aima-pseudocode](https://github.com/aimacode/aima-pseudocode); "(3e)" marks an algorithm whose pseudocode is only in the 3rd edition, and `—` one that is described in the text, or is not from the book.

| Figure | Name (in 4th edition) | Code | Tests |
|:-------|:----------------------|:-----|:------|
| — | Environment | [`Environment`](aima/agent/Environment.cs) | [`AgentsExtrasTest`](aima.Tests/AgentsExtrasTest.cs) |
| — | Agent | [`Agent`](aima/agent/Agent.cs) | [`AgentsExtrasTest`](aima.Tests/AgentsExtrasTest.cs) |
| — | Random-Agent-Program | [`RandomAgentProgram`](aima/agent/impl/aprog/RandomAgentProgram.cs) | [`AgentsExtrasTest`](aima.Tests/AgentsExtrasTest.cs) |
| — | Random-Vacuum-Agent | [`RandomVacuumAgent`](aima/environment/vacuum/RandomVacuumAgent.cs) | [`AgentsExtrasTest`](aima.Tests/AgentsExtrasTest.cs) |
| — | Table-Driven-Vacuum-Agent | [`TableDrivenVacuumAgent`](aima/environment/vacuum/TableDrivenVacuumAgent.cs) | [`AgentsExtrasTest`](aima.Tests/AgentsExtrasTest.cs) |
| 2.7 | Table-Driven-Agent | [`TableDrivenAgentProgram`](aima/agent/impl/aprog/TableDrivenAgentProgram.cs) | [`AgentsExtrasTest`](aima.Tests/AgentsExtrasTest.cs) |
| 2.8 | Reflex-Vacuum-Agent | [`ReflexVacuumAgent`](aima/environment/vacuum/ReflexVacuumAgent.cs) | [`ReflexVacuumAgentTest`](aima.Tests/ReflexVacuumAgentTest.cs) |
| 2.10 | Simple-Reflex-Agent | [`SimpleReflexAgentProgram`](aima/agent/impl/aprog/SimpleReflexAgentProgram.cs) | — |
| 2.12 | Model-Based-Reflex-Agent | [`ModelBasedReflexAgentProgram`](aima/agent/impl/aprog/ModelBasedReflexAgentProgram.cs) | — |
| — | Model-Based-Vacuum-Agent | [`ModelBasedVacuumAgent`](aima/environment/vacuum/ModelBasedVacuumAgent.cs) | [`AgentsExtrasTest`](aima.Tests/AgentsExtrasTest.cs) |
| 3.1 (3e) | Simple-Problem-Solving-Agent | [`SimpleProblemSolvingAgent`](aima/search/framework/SimpleProblemSolvingAgent.cs) | — |
| — | Romania | [`SimplifiedRoadMapOfPartOfRomania`](aima/environment/map/SimplifiedRoadMapOfPartOfRomania.cs) | [`RomaniaMapTest`](aima.Tests/RomaniaMapTest.cs) |
| — | Node | [`Node`](aima/search/framework/Node.cs) | [`UninformedSearchTest`](aima.Tests/UninformedSearchTest.cs) |
| 3.7 | Best-First-Search | [`BestFirstSearch`](aima/search/informed/BestFirstSearch.cs) | [`InformedSearchTest`](aima.Tests/InformedSearchTest.cs) |
| 3.7 (3e) | Tree-Search | [`TreeSearch`](aima/search/framework/qsearch/TreeSearch.cs) | [`UninformedSearchTest`](aima.Tests/UninformedSearchTest.cs) |
| 3.7 (3e) | Graph-Search | [`GraphSearch`](aima/search/framework/qsearch/GraphSearch.cs) | [`SearchExtrasTest`](aima.Tests/SearchExtrasTest.cs) |
| 3.9 | Breadth-First-Search | [`BreadthFirstSearch`](aima/search/uninformed/BreadthFirstSearch.cs) | [`UninformedSearchTest`](aima.Tests/UninformedSearchTest.cs) |
| 3.9 | Uniform-Cost-Search | [`UniformCostSearch`](aima/search/uninformed/UniformCostSearch.cs) | [`UninformedSearchTest`](aima.Tests/UninformedSearchTest.cs) |
| — | Depth-First-Search | [`DepthFirstSearch`](aima/search/uninformed/DepthFirstSearch.cs) | [`UninformedSearchTest`](aima.Tests/UninformedSearchTest.cs) |
| 3.12 | Depth-Limited-Search | [`DepthLimitedSearch`](aima/search/uninformed/DepthLimitedSearch.cs) | [`UninformedSearchTest`](aima.Tests/UninformedSearchTest.cs) |
| 3.12 | Iterative-Deepening-Search | [`IterativeDeepeningSearch`](aima/search/uninformed/IterativeDeepeningSearch.cs) | [`UninformedSearchTest`](aima.Tests/UninformedSearchTest.cs) |
| 3.14 | BiBF-Search | [`BidirectionalBestFirstSearch`](aima/search/uninformed/BidirectionalBestFirstSearch.cs) | [`UninformedSearchTest`](aima.Tests/UninformedSearchTest.cs) |
| — | Greedy-Best-First-Search | [`GreedyBestFirstSearch`](aima/search/informed/GreedyBestFirstSearch.cs) | [`InformedSearchTest`](aima.Tests/InformedSearchTest.cs) |
| — | A\*-Search | [`AStarSearch`](aima/search/informed/AStarSearch.cs) | [`InformedSearchTest`](aima.Tests/InformedSearchTest.cs) |
| — | Iterative-Deepening-A\*-Search | [`IterativeDeepeningAStarSearch`](aima/search/informed/IterativeDeepeningAStarSearch.cs) | [`SearchExtrasTest`](aima.Tests/SearchExtrasTest.cs) |
| 3.22 | Recursive-Best-First-Search | [`RecursiveBestFirstSearch`](aima/search/informed/RecursiveBestFirstSearch.cs) | [`InformedSearchTest`](aima.Tests/InformedSearchTest.cs) |
| §3.5.5 | SMA\* | [`SMAStarSearch`](aima/search/informed/SMAStarSearch.cs) | [`InformedSearchTest`](aima.Tests/InformedSearchTest.cs) |
| — | Grid-Problem | [`GridProblem`](aima/environment/grid/GridProblem.cs) | [`SearchExtrasTest`](aima.Tests/SearchExtrasTest.cs) |
| — | Pour-Problem | [`PourProblem`](aima/environment/pour/PourProblem.cs) | [`SearchExtrasTest`](aima.Tests/SearchExtrasTest.cs) |
| — | Traveling-Salesman-Problem | [`TravelingSalesmanProblem`](aima/environment/tsp/TravelingSalesmanProblem.cs) | [`SearchExtrasTest`](aima.Tests/SearchExtrasTest.cs) |
| 4.2 | Hill-Climbing | [`HillClimbingSearch`](aima/search/Local/HillClimbingSearch.cs) | [`LocalSearchTest`](aima.Tests/LocalSearchTest.cs) |
| — | Stochastic-Hill-Climbing | [`StochasticHillClimbingSearch`](aima/search/Local/StochasticHillClimbingSearch.cs) | [`SearchExtrasTest`](aima.Tests/SearchExtrasTest.cs) |
| — | First-Choice-Hill-Climbing | [`FirstChoiceHillClimbingSearch`](aima/search/Local/FirstChoiceHillClimbingSearch.cs) | [`SearchExtrasTest`](aima.Tests/SearchExtrasTest.cs) |
| — | Random-Restart-Hill-Climbing | [`RandomRestartHillClimbingSearch`](aima/search/Local/RandomRestartHillClimbingSearch.cs) | [`SearchExtrasTest`](aima.Tests/SearchExtrasTest.cs) |
| — | Peak-Finding-Problem | [`PeakFindingProblem`](aima/environment/grid/PeakFindingProblem.cs) | [`SearchExtrasTest`](aima.Tests/SearchExtrasTest.cs) |
| 4.4 | Simulated-Annealing | [`SimulatedAnnealingSearch`](aima/search/Local/SimulatedAnnealingSearch.cs) | [`LocalSearchTest`](aima.Tests/LocalSearchTest.cs) |
| — | Local-Beam-Search | [`LocalBeamSearch`](aima/search/Local/LocalBeamSearch.cs) | [`SearchExtrasTest`](aima.Tests/SearchExtrasTest.cs) |
| 4.7 | Genetic-Algorithm | [`GeneticAlgorithm`](aima/search/Local/GeneticAlgorithm.cs) | [`LocalSearchTest`](aima.Tests/LocalSearchTest.cs) |
| 4.10 | And-Or-Graph-Search | [`AndOrSearch`](aima/search/nondeterministic/AndOrSearch.cs) | [`AndOrSearchTest`](aima.Tests/AndOrSearchTest.cs) |
| — | One-Dimensional-State-Space | [`OneDimStateSpace`](aima/environment/onedim/OneDimStateSpace.cs) | [`SearchExtrasTest`](aima.Tests/SearchExtrasTest.cs) |
| — | Online-Search-Problem | [`OnlineSearchProblem`](aima/search/online/OnlineSearchProblem.cs) | [`SearchExtrasTest`](aima.Tests/SearchExtrasTest.cs) |
| 4.20 | Online-DFS-Agent | [`OnlineDFSAgent`](aima/search/online/OnlineDFSAgent.cs) | [`SearchExtrasTest`](aima.Tests/SearchExtrasTest.cs) |
| 4.23 | LRTA\*-Agent | [`LRTAStarAgent`](aima/search/online/LRTAStarAgent.cs) | [`SearchExtrasTest`](aima.Tests/SearchExtrasTest.cs) |
| 5.3 | Minimax-Search | [`MinimaxSearch`](aima/search/adversarial/MinimaxSearch.cs) | [`MinimaxSearchTest`](aima.Tests/adversarial/MinimaxSearchTest.cs) |
| 5.7 | Alpha-Beta-Search | [`AlphaBetaSearch`](aima/search/adversarial/AlphaBetaSearch.cs) | [`AlphaBetaSearchTest`](aima.Tests/adversarial/AlphaBetaSearchTest.cs) |
| — | Alpha-Beta-Cutoff-Search | [`AlphaBetaCutoffSearch`](aima/search/adversarial/AlphaBetaCutoffSearch.cs) | [`GamesExtrasTest`](aima.Tests/GamesExtrasTest.cs) |
| — | Iterative-Deepening-Alpha-Beta-Search | [`IterativeDeepeningAlphaBetaSearch`](aima/search/adversarial/IterativeDeepeningAlphaBetaSearch.cs) | [`IterativeDeepeningAlphaBetaSearchTest`](aima.Tests/adversarial/IterativeDeepeningAlphaBetaSearchTest.cs) |
| — | Stochastic-Game | [`StochasticGame`](aima/search/adversarial/StochasticGame.cs) | [`GamesExtrasTest`](aima.Tests/GamesExtrasTest.cs) |
| — | Expectiminimax | [`ExpectiminimaxSearch`](aima/search/adversarial/ExpectiminimaxSearch.cs) | [`GamesExtrasTest`](aima.Tests/GamesExtrasTest.cs) |
| — | Random-Player | [`RandomPlayer`](aima/search/adversarial/RandomPlayer.cs) | [`GamesExtrasTest`](aima.Tests/GamesExtrasTest.cs) |
| — | Play-Game | [`GamePlay`](aima/search/adversarial/GamePlay.cs) | [`GamesExtrasTest`](aima.Tests/GamesExtrasTest.cs) |
| 5.11 | Monte-Carlo-Tree-Search | [`MonteCarloTreeSearch`](aima/search/adversarial/MonteCarloTreeSearch.cs) | [`AdversarialSearchTest`](aima.Tests/AdversarialSearchTest.cs) |
| — | CSP | [`CSP`](aima/search/csp/CSP.cs) | [`CspTest`](aima.Tests/CspTest.cs) |
| — | Map-CSP | [`MapCSP`](aima/search/csp/examples/MapCSP.cs) | [`CspTest`](aima.Tests/CspTest.cs) |
| — | Map-Coloring-CSP | [`MapColoringCSP`](aima/search/csp/examples/MapColoringCSP.cs) | [`CspExtrasTest`](aima.Tests/CspExtrasTest.cs) |
| — | Cryptarithmetic | [`NaryCSPExamples`](aima/search/csp/examples/NaryCSPExamples.cs) | [`NaryCspTest`](aima.Tests/NaryCspTest.cs) |
| 6.3 | AC-3 | [`AC3Strategy`](aima/search/csp/solver/inference/AC3Strategy.cs) | [`CspExtrasTest`](aima.Tests/CspExtrasTest.cs) |
| — | AC-3b | [`AC3bStrategy`](aima/search/csp/solver/inference/AC3bStrategy.cs) | [`CspExtrasTest`](aima.Tests/CspExtrasTest.cs) |
| — | AC-4 | [`AC4Strategy`](aima/search/csp/solver/inference/AC4Strategy.cs) | [`CspExtrasTest`](aima.Tests/CspExtrasTest.cs) |
| — | Arc-Heuristics (dom_j_up) | [`ArcHeuristic`](aima/search/csp/solver/inference/ArcHeuristic.cs) | [`CspExtrasTest`](aima.Tests/CspExtrasTest.cs) |
| — | Forward-Checking | [`ForwardCheckingStrategy`](aima/search/csp/solver/inference/ForwardCheckingStrategy.cs) | [`CspTest`](aima.Tests/CspTest.cs) |
| 6.5 | Backtracking-Search | [`AbstractBacktrackingSolver`](aima/search/csp/solver/AbstractBacktrackingSolver.cs) | [`CspTest`](aima.Tests/CspTest.cs) |
| 6.9 | Min-Conflicts | [`MinConflictsSolver`](aima/search/csp/solver/MinConflictsSolver.cs) | [`CspTest`](aima.Tests/CspTest.cs) |
| 6.11 | Tree-CSP-Solver | [`TreeCspSolver`](aima/search/csp/solver/TreeCspSolver.cs) | [`CspTest`](aima.Tests/CspTest.cs) |
| — | N-ary-CSP | [`NaryCSP`](aima/search/csp/NaryCSP.cs) | [`NaryCspTest`](aima.Tests/NaryCspTest.cs) |
| — | N-ary-Constraint | [`NaryConstraint`](aima/search/csp/NaryConstraint.cs) | [`NaryCspTest`](aima.Tests/NaryCspTest.cs) |
| — | AC-Solver (GAC, domain splitting) | [`ACSolver`](aima/search/csp/solver/ACSolver.cs) | [`NaryCspTest`](aima.Tests/NaryCspTest.cs) |
| — | AC-Search-Solver | [`ACSearchSolver`](aima/search/csp/solver/ACSearchSolver.cs) | [`NaryCspTest`](aima.Tests/NaryCspTest.cs) |
| — | GAC-Heuristics (sat_up) | [`GacHeuristic`](aima/search/csp/solver/GacHeuristic.cs) | [`NaryCspTest`](aima.Tests/NaryCspTest.cs) |
| — | Sudoku | [`SudokuCSP`](aima/search/csp/examples/SudokuCSP.cs) | [`CspExtrasTest`](aima.Tests/CspExtrasTest.cs) |
| — | Zebra | [`ZebraCSP`](aima/search/csp/examples/ZebraCSP.cs) | [`CspExtrasTest`](aima.Tests/CspExtrasTest.cs) |
| — | Crossword | [`CrosswordCSP`](aima/search/csp/examples/CrosswordCSP.cs) | [`NaryCspTest`](aima.Tests/NaryCspTest.cs) |
| — | Kakuro | [`KakuroCSP`](aima/search/csp/examples/KakuroCSP.cs) | [`NaryCspTest`](aima.Tests/NaryCspTest.cs) |
| — | Knowledge-Base | [`KnowledgeBase`](aima/logic/propositional/kb/KnowledgeBase.cs) | [`PropositionalInferenceTest`](aima.Tests/PropositionalInferenceTest.cs) |
| 7.1 | KB-Agent | [`KBAgent`](aima/logic/propositional/agent/KBAgent.cs) | — |
| — | Propositional-Logic-Sentence | [`Sentence`](aima/logic/propositional/parsing/ast/Sentence.cs) | [`PropositionalLogicTest`](aima.Tests/PropositionalLogicTest.cs) |
| 7.10 | TT-Entails | [`TTEntails`](aima/logic/propositional/inference/TTEntails.cs) | [`PropositionalInferenceTest`](aima.Tests/PropositionalInferenceTest.cs) |
| — | Convert-to-CNF | [`ConvertToCNF`](aima/logic/propositional/transformations/ConvertToCNF.cs) | [`PropositionalLogicTest`](aima.Tests/PropositionalLogicTest.cs) |
| 7.13 | PL-Resolution | [`PLResolution`](aima/logic/propositional/inference/PLResolution.cs) | [`PropositionalInferenceTest`](aima.Tests/PropositionalInferenceTest.cs) |
| 7.15 | PL-FC-Entails? | [`PLFCEntails`](aima/logic/propositional/inference/PLFCEntails.cs) | [`PropositionalInferenceTest`](aima.Tests/PropositionalInferenceTest.cs) |
| 7.17 | DPLL-Satisfiable? | [`DPLL`](aima/logic/propositional/inference/DPLL.cs) | [`PropositionalInferenceTest`](aima.Tests/PropositionalInferenceTest.cs) |
| — | DPLL branching heuristics (MOMS, MOMSF, POSIT, ZM, DLIS, DLCS, JW, JW2) | [`BranchingHeuristics`](aima/logic/propositional/inference/BranchingHeuristic.cs) | [`SatSolverTest`](aima.Tests/SatSolverTest.cs) |
| — | CDCL | [`CDCL`](aima/logic/propositional/inference/CDCL.cs) | [`SatSolverTest`](aima.Tests/SatSolverTest.cs) |
| — | Two-Watched-Literals | [`TwoWLClauseDatabase`](aima/logic/propositional/inference/TwoWLClauseDatabase.cs) | [`SatSolverTest`](aima.Tests/SatSolverTest.cs) |
| — | Restart strategies (Luby, Glucose) | [`RestartStrategies`](aima/logic/propositional/inference/RestartStrategy.cs) | [`SatSolverTest`](aima.Tests/SatSolverTest.cs) |
| 7.18 | WalkSAT | [`WalkSAT`](aima/logic/propositional/inference/WalkSAT.cs) | [`PropositionalInferenceTest`](aima.Tests/PropositionalInferenceTest.cs) |
| — | Map-Coloring-SAT | [`MapColoringSAT`](aima/logic/propositional/inference/MapColoringSAT.cs) | [`SatSolverTest`](aima.Tests/SatSolverTest.cs) |
| 7.20 | Hybrid-Wumpus-Agent | [`HybridWumpusAgent`](aima/environment/wumpusworld/HybridWumpusAgent.cs) | [`WumpusWorldTest`](aima.Tests/WumpusWorldTest.cs) |
| 7.22 | SATPlan | [`SATPlan`](aima/logic/propositional/inference/SATPlan.cs) | [`PropositionalInferenceTest`](aima.Tests/PropositionalInferenceTest.cs) |
| 9.1 | Unify | [`Unifier`](aima/logic/fol/Unifier.cs) | [`UnifyMMTest`](aima.Tests/UnifyMMTest.cs) |
| — | Unify (Martelli-Montanari) | [`MartelliMontanariUnifier`](aima/logic/fol/MartelliMontanariUnifier.cs) | [`UnifyMMTest`](aima.Tests/UnifyMMTest.cs) |
| 9.3 | FOL-FC-Ask | [`FOLFCAsk`](aima/logic/fol/inference/FOLFCAsk.cs) | — |
| 9.6 | FOL-BC-Ask | [`FOLBCAsk`](aima/logic/fol/inference/FOLBCAsk.cs) | — |
| 9.8 | Append | [`Append`](aima/logic/fol/inference/compiled/Append.cs) | [`CompiledAppendTest`](aima.Tests/CompiledAppendTest.cs) |
| — | Convert-to-CNF (first-order) | [`CNFConverter`](aima/logic/fol/CNFConverter.cs) | — |
| — | Resolution | [`FOLTFMResolution`](aima/logic/fol/inference/FOLTFMResolution.cs) | [`FOLResolutionExtrasTest`](aima.Tests/FOLResolutionExtrasTest.cs) |
| — | Demodulation | [`Demodulation`](aima/logic/fol/inference/Demodulation.cs) | [`FOLResolutionExtrasTest`](aima.Tests/FOLResolutionExtrasTest.cs) |
| — | Paramodulation | [`Paramodulation`](aima/logic/fol/inference/Paramodulation.cs) | [`FOLResolutionExtrasTest`](aima.Tests/FOLResolutionExtrasTest.cs) |
| — | Subsumption | [`SubsumptionElimination`](aima/logic/fol/SubsumptionElimination.cs) | — |
| 11.1 | Air-Cargo-Transport-Problem | [`PlanningProblemFactory`](aima/logic/planning/PlanningProblemFactory.cs) | [`StateSpacePlanningTest`](aima.Tests/StateSpacePlanningTest.cs) |
| 11.2 | Spare-Tire-Problem | [`PlanningProblemFactory`](aima/logic/planning/PlanningProblemFactory.cs) | [`StateSpacePlanningTest`](aima.Tests/StateSpacePlanningTest.cs) |
| 11.4 | Blocks-World | [`PlanningProblemFactory`](aima/logic/planning/PlanningProblemFactory.cs) | [`StateSpacePlanningTest`](aima.Tests/StateSpacePlanningTest.cs) |
| 10.7 (3e) | Have-Cake-And-Eat-Cake-Too-Problem | [`PlanningProblemFactory`](aima/logic/planning/PlanningProblemFactory.cs) | [`GraphPlanTest`](aima.Tests/GraphPlanTest.cs) |
| — | Forward-State-Space-Search | [`ForwardPlan`](aima/logic/planning/ForwardPlan.cs) | [`StateSpacePlanningTest`](aima.Tests/StateSpacePlanningTest.cs) |
| — | Backward-State-Space-Search | [`BackwardPlan`](aima/logic/planning/BackwardPlan.cs) | [`StateSpacePlanningTest`](aima.Tests/StateSpacePlanningTest.cs) |
| — | Planning-Graph | [`PlanningGraph`](aima/logic/planning/PlanningGraph.cs) | [`GraphPlanTest`](aima.Tests/GraphPlanTest.cs) |
| 10.9 (3e) | Graphplan | [`GraphPlan`](aima/logic/planning/GraphPlan.cs) | [`GraphPlanTest`](aima.Tests/GraphPlanTest.cs) |
| — | Linearize | [`Linearize`](aima/logic/planning/Linearize.cs) | [`GraphPlanTest`](aima.Tests/GraphPlanTest.cs) |
| — | Partial-Order-Planner | [`PartialOrderPlanner`](aima/logic/planning/PartialOrderPlanner.cs) | [`PartialOrderPlannerTest`](aima.Tests/PartialOrderPlannerTest.cs) |
| — | SATPlan (planning problem) | [`SATPlanner`](aima/logic/planning/SATPlanner.cs) | [`StateSpacePlanningTest`](aima.Tests/StateSpacePlanningTest.cs) |
| — | CSPlan | [`CSPlan`](aima/logic/planning/CSPlan.cs) | [`CSPlanTest`](aima.Tests/CSPlanTest.cs) |
| 11.7 | Refinement-High-Level-Actions | [`HighLevelAction`](aima/logic/planning/hierarchicalsearch/HighLevelAction.cs) | [`PlanningTest`](aima.Tests/PlanningTest.cs) |
| 11.8 | Hierarchical-Search | [`HierarchicalSearchAlgorithm`](aima/logic/planning/hierarchicalsearch/HierarchicalSearchAlgorithm.cs) | [`PlanningTest`](aima.Tests/PlanningTest.cs) |
| 11.11 | Angelic-Search | [`AngelicSearchAlgorithm`](aima/logic/planning/hierarchicalsearch/AngelicSearchAlgorithm.cs) | [`PlanningTest`](aima.Tests/PlanningTest.cs) |
| 11.13 | Job-Shop-Scheduling-Problem | [`JobShopSchedulingProblem`](aima/logic/planning/scheduling/JobShopSchedulingProblem.cs) | [`PlanningTest`](aima.Tests/PlanningTest.cs) |
| 12.1 | DT-Agent | [`DTAgent`](aima/agent/DTAgent.cs) | [`DTAgentTest`](aima.Tests/DTAgentTest.cs) |
| — | Probability-Distribution | [`ProbabilityTable`](aima/probability/util/ProbabilityTable.cs) | [`TemporalInferenceTest`](aima.Tests/TemporalInferenceTest.cs) |
| — | Full-Joint-Distribution | [`FullJointDistribution`](aima/probability/full/FullJointDistribution.cs) | [`FullJointDistributionTest`](aima.Tests/FullJointDistributionTest.cs) |
| — | Bayesian-Network | [`BayesNet`](aima/probability/bayes/impl/BayesNet.cs) | [`BayesInferenceTest`](aima.Tests/BayesInferenceTest.cs) |
| — | Hybrid-Bayesian-Network | [`ContinuousBayesNode`](aima/probability/bayes/hybrid/ContinuousBayesNode.cs) | [`HybridAndDiscreteBayesNetTest`](aima.Tests/HybridAndDiscreteBayesNetTest.cs) |
| — | Read-BIF | [`BIFReader`](aima/probability/bayes/BIFReader.cs) | [`HybridAndDiscreteBayesNetTest`](aima.Tests/HybridAndDiscreteBayesNetTest.cs) |
| 13.11 | Enumeration-Ask | [`EnumerationAsk`](aima/probability/bayes/exact/EnumerationAsk.cs) | [`BayesInferenceTest`](aima.Tests/BayesInferenceTest.cs) |
| 13.13 | Elimination-Ask | [`EliminationAsk`](aima/probability/bayes/exact/EliminationAsk.cs) | [`BayesInferenceTest`](aima.Tests/BayesInferenceTest.cs) |
| 13.16 | Prior-Sample | [`PriorSample`](aima/probability/bayes/approx/PriorSample.cs) | [`BayesInferenceTest`](aima.Tests/BayesInferenceTest.cs) |
| 13.17 | Rejection-Sampling | [`RejectionSampling`](aima/probability/bayes/approx/RejectionSampling.cs) | [`BayesInferenceTest`](aima.Tests/BayesInferenceTest.cs) |
| 13.18 | Likelihood-Weighting | [`LikelihoodWeighting`](aima/probability/bayes/approx/LikelihoodWeighting.cs) | [`BayesInferenceTest`](aima.Tests/BayesInferenceTest.cs) |
| 13.20 | Gibbs-Ask | [`GibbsAsk`](aima/probability/bayes/approx/GibbsAsk.cs) | [`BayesInferenceTest`](aima.Tests/BayesInferenceTest.cs) |
| — | Hidden-Markov-Model | [`HMM`](aima/probability/hmm/impl/HMM.cs) | [`TemporalInferenceTest`](aima.Tests/TemporalInferenceTest.cs) |
| 14.4 | Forward-Backward | [`HMMForwardBackward`](aima/probability/hmm/exact/HMMForwardBackward.cs) | [`TemporalInferenceTest`](aima.Tests/TemporalInferenceTest.cs) |
| 14.6 | Fixed-Lag-Smoothing | [`FixedLagSmoothing`](aima/probability/hmm/exact/FixedLagSmoothing.cs) | [`TemporalInferenceTest`](aima.Tests/TemporalInferenceTest.cs) |
| — | Viterbi | [`Viterbi`](aima/probability/hmm/exact/Viterbi.cs) | [`TemporalModelsTest`](aima.Tests/TemporalModelsTest.cs) |
| — | Kalman-Filter | [`KalmanFilter`](aima/probability/kalman/KalmanFilter.cs) | [`TemporalModelsTest`](aima.Tests/TemporalModelsTest.cs) |
| — | Dynamic-Bayesian-Network | [`DynamicBayesNet`](aima/probability/bayes/impl/DynamicBayesNet.cs) | [`TemporalInferenceTest`](aima.Tests/TemporalInferenceTest.cs) |
| — | DBN-Unrolling | [`DBNUnrolling`](aima/probability/bayes/exact/DBNUnrolling.cs) | [`TemporalModelsTest`](aima.Tests/TemporalModelsTest.cs) |
| 14.17 | Particle-Filtering | [`ParticleFiltering`](aima/probability/bayes/approx/ParticleFiltering.cs) | [`TemporalInferenceTest`](aima.Tests/TemporalInferenceTest.cs) |
| 15.5 | OUPM | [`CitationWorld`](aima/probability/programming/CitationWorld.cs) | [`ProbabilisticProgrammingTest`](aima.Tests/ProbabilisticProgrammingTest.cs) |
| 15.6 | Net-Visa | [`SeismicWorld`](aima/probability/programming/SeismicWorld.cs) | [`ProbabilisticProgrammingTest`](aima.Tests/ProbabilisticProgrammingTest.cs) |
| 15.9 | Radar | [`RadarWorld`](aima/probability/programming/RadarWorld.cs) | [`ProbabilisticProgrammingTest`](aima.Tests/ProbabilisticProgrammingTest.cs) |
| 15.11 | Generate-Image | [`GenerateImage`](aima/probability/programming/GenerateImage.cs) | [`ProbabilisticProgrammingTest`](aima.Tests/ProbabilisticProgrammingTest.cs) |
| 15.15 | Generate-Markov-Letters | [`GenerateMarkovLetters`](aima/probability/programming/GenerateMarkovLetters.cs) | [`ProbabilisticProgrammingTest`](aima.Tests/ProbabilisticProgrammingTest.cs) |
| 16.9 | Information-Gathering-Agent | [`InformationGatheringAgent`](aima/probability/InformationGatheringAgent.cs) | [`InformationGatheringAgentTest`](aima.Tests/InformationGatheringAgentTest.cs) |
| — | Markov-Decision-Process | [`MDP`](aima/probability/mdp/impl/MDP.cs) | [`MarkovDecisionProcessTest`](aima.Tests/MarkovDecisionProcessTest.cs) |
| — | Sequential-Decision-Environment | [`CellWorldFactory`](aima/environment/cellworld/CellWorldFactory.cs) | [`MarkovDecisionProcessTest`](aima.Tests/MarkovDecisionProcessTest.cs) |
| 17.6 | Value-Iteration | [`ValueIteration`](aima/probability/mdp/search/ValueIteration.cs) | [`MarkovDecisionProcessTest`](aima.Tests/MarkovDecisionProcessTest.cs) |
| 17.9 | Policy-Iteration | [`PolicyIteration`](aima/probability/mdp/search/PolicyIteration.cs) | [`MarkovDecisionProcessTest`](aima.Tests/MarkovDecisionProcessTest.cs) |
| 17.16 | POMDP-Value-Iteration | [`POMDPValueIteration`](aima/probability/mdp/search/POMDPValueIteration.cs) | [`MarkovDecisionProcessTest`](aima.Tests/MarkovDecisionProcessTest.cs) |
| — | Dynamic-Decision-Network | [`DynamicDecisionNetwork`](aima/probability/mdp/search/DynamicDecisionNetwork.cs) | [`DynamicDecisionNetworkTest`](aima.Tests/DynamicDecisionNetworkTest.cs) |
| 18.1 | Doubles-Tennis-Problem | [`PlanningProblemFactory`](aima/logic/planning/PlanningProblemFactory.cs) | [`MultiagentPlanningTest`](aima.Tests/MultiagentPlanningTest.cs) |
| — | Iterated-Dominance | [`NormalFormGame`](aima/gametheory/NormalFormGame.cs) | [`GameTheoryTest`](aima.Tests/GameTheoryTest.cs) |
| — | Pure-Nash-Equilibria | [`NormalFormGame`](aima/gametheory/NormalFormGame.cs) | [`GameTheoryTest`](aima.Tests/GameTheoryTest.cs) |
| — | Zero-Sum-Game (LP) | [`NormalFormGame`](aima/gametheory/NormalFormGame.cs) | [`GameTheoryTest`](aima.Tests/GameTheoryTest.cs) |
| — | Shapley-Value | [`CooperativeGame`](aima/gametheory/CooperativeGame.cs) | [`GameTheoryTest`](aima.Tests/GameTheoryTest.cs) |
| — | Core | [`CooperativeGame`](aima/gametheory/CooperativeGame.cs) | [`GameTheoryTest`](aima.Tests/GameTheoryTest.cs) |
| — | Voting (plurality, Borda, Condorcet) | [`SocialChoice`](aima/gametheory/SocialChoice.cs) | [`GameTheoryTest`](aima.Tests/GameTheoryTest.cs) |
| — | Vickrey-Auction | [`Mechanisms`](aima/gametheory/Mechanisms.cs) | [`GameTheoryTest`](aima.Tests/GameTheoryTest.cs) |
| — | Contract-Net-Protocol | [`Mechanisms`](aima/gametheory/Mechanisms.cs) | [`GameTheoryTest`](aima.Tests/GameTheoryTest.cs) |
| — | Alternating-Offers-Bargaining | [`Mechanisms`](aima/gametheory/Mechanisms.cs) | [`GameTheoryTest`](aima.Tests/GameTheoryTest.cs) |
| 19.5 | Learn-Decision-Tree | [`DecisionTreeLearner`](aima/learning/learners/DecisionTreeLearner.cs) | [`LearningTest`](aima.Tests/LearningTest.cs) |
| 19.8 | Model-Selection | [`CrossValidation`](aima/learning/inductive/CrossValidation.cs) | [`LearningTest`](aima.Tests/LearningTest.cs) |
| 19.11 | Decision-List-Learning | [`DecisionListLearner`](aima/learning/learners/DecisionListLearner.cs) | [`LearningTest`](aima.Tests/LearningTest.cs) |
| 19.25 | AdaBoost | [`AdaBoostLearner`](aima/learning/learners/AdaBoostLearner.cs) | [`LearningTest`](aima.Tests/LearningTest.cs) |
| — | K-Nearest-Neighbors | [`KNearestNeighborsLearner`](aima/learning/numeric/KNearestNeighborsLearner.cs) | [`LearningFromExamplesTest`](aima.Tests/LearningFromExamplesTest.cs) |
| — | Linear-Regression | [`LinearRegression`](aima/learning/numeric/LinearRegression.cs) | [`LearningFromExamplesTest`](aima.Tests/LearningFromExamplesTest.cs) |
| — | Logistic-Regression | [`LogisticRegression`](aima/learning/numeric/LinearRegression.cs) | [`LearningFromExamplesTest`](aima.Tests/LearningFromExamplesTest.cs) |
| — | Perceptron | [`PerceptronLearner`](aima/learning/neural/NeuralNetworkLearner.cs) | [`LearningFromExamplesTest`](aima.Tests/LearningFromExamplesTest.cs) |
| 18.24 (3e) | Back-Prop-Learning | [`NeuralNetworkLearner`](aima/learning/neural/NeuralNetworkLearner.cs) | [`LearningFromExamplesTest`](aima.Tests/LearningFromExamplesTest.cs) |
| — | Support-Vector-Machine (SMO) | [`SVC`](aima/learning/numeric/SupportVectorMachine.cs) | [`LearningFromExamplesTest`](aima.Tests/LearningFromExamplesTest.cs) |
| — | Support-Vector-Regression | [`SVR`](aima/learning/numeric/SupportVectorMachine.cs) | [`LearningFromExamplesTest`](aima.Tests/LearningFromExamplesTest.cs) |
| — | Ensemble-Learning | [`EnsembleLearner`](aima/learning/learners/EnsembleLearner.cs) | [`LearningFromExamplesTest`](aima.Tests/LearningFromExamplesTest.cs) |
| — | Random-Forest | [`RandomForestLearner`](aima/learning/learners/EnsembleLearner.cs) | [`LearningFromExamplesTest`](aima.Tests/LearningFromExamplesTest.cs) |
| — | Weighted-Replicate | [`ReplicatedWeightedLearner`](aima/learning/learners/EnsembleLearner.cs) | [`LearningFromExamplesTest`](aima.Tests/LearningFromExamplesTest.cs) |
| 19.2 (3e) | Current-Best-Learning | [`CurrentBestLearning`](aima/learning/knowledge/CurrentBestLearning.cs) | [`KnowledgeInLearningTest`](aima.Tests/KnowledgeInLearningTest.cs) |
| 19.3 (3e) | Version-Space-Learning | [`VersionSpaceLearning`](aima/learning/knowledge/VersionSpaceLearning.cs) | [`KnowledgeInLearningTest`](aima.Tests/KnowledgeInLearningTest.cs) |
| 19.8 (3e) | Minimal-Consistent-Det | [`MinimalConsistentDet`](aima/learning/knowledge/VersionSpaceLearning.cs) | [`KnowledgeInLearningTest`](aima.Tests/KnowledgeInLearningTest.cs) |
| 19.12 (3e) | FOIL | [`FOILContainer`](aima/learning/knowledge/FOIL.cs) | [`KnowledgeInLearningTest`](aima.Tests/KnowledgeInLearningTest.cs) |
| — | Naive-Bayes | [`NaiveBayesLearner`](aima/learning/learners/NaiveBayesLearner.cs) | [`LearningProbabilisticModelsTest`](aima.Tests/LearningProbabilisticModelsTest.cs) |
| — | Gaussian-Naive-Bayes | [`GaussianNaiveBayesLearner`](aima/learning/numeric/GaussianNaiveBayesLearner.cs) | [`LearningProbabilisticModelsTest`](aima.Tests/LearningProbabilisticModelsTest.cs) |
| — | Counting-Probability-Distribution | [`CountingProbDist`](aima/probability/util/CountingProbDist.cs) | [`LearningProbabilisticModelsTest`](aima.Tests/LearningProbabilisticModelsTest.cs) |
| — | EM (mixture of Gaussians) | [`GaussianMixtureEM`](aima/learning/unsupervised/GaussianMixtureEM.cs) | [`LearningProbabilisticModelsTest`](aima.Tests/LearningProbabilisticModelsTest.cs) |
| — | EM (Bayes net with a hidden variable) | [`NaiveBayesEM`](aima/learning/unsupervised/GaussianMixtureEM.cs) | [`LearningProbabilisticModelsTest`](aima.Tests/LearningProbabilisticModelsTest.cs) |
| — | Baum-Welch | [`BaumWelch`](aima/probability/hmm/learning/BaumWelch.cs) | [`LearningProbabilisticModelsTest`](aima.Tests/LearningProbabilisticModelsTest.cs) |
| — | Dense-Network (back-propagation) | [`DenseNetwork`](aima/learning/deep/DenseNetwork.cs) | [`DeepLearningTest`](aima.Tests/DeepLearningTest.cs) |
| — | Stochastic-Gradient-Descent | [`StochasticGradientDescent`](aima/learning/deep/DenseNetwork.cs) | [`DeepLearningTest`](aima.Tests/DeepLearningTest.cs) |
| — | Adam | [`Adam`](aima/learning/deep/DenseNetwork.cs) | [`DeepLearningTest`](aima.Tests/DeepLearningTest.cs) |
| — | Convolution, Pooling, Batch-Normalization | [`ConvLayer1D`](aima/learning/deep/Layers.cs) | [`DeepLearningTest`](aima.Tests/DeepLearningTest.cs) |
| 22.2 | Passive-ADP-Agent | [`PassiveADPAgent`](aima/learning/reinforcement/agent/PassiveADPAgent.cs) | [`ReinforcementLearningTest`](aima.Tests/ReinforcementLearningTest.cs) |
| 22.4 | Passive-TD-Agent | [`PassiveTDAgent`](aima/learning/reinforcement/agent/PassiveTDAgent.cs) | [`ReinforcementLearningTest`](aima.Tests/ReinforcementLearningTest.cs) |
| 22.8 | Q-Learning-Agent | [`QLearningAgent`](aima/learning/reinforcement/agent/QLearningAgent.cs) | [`ReinforcementLearningTest`](aima.Tests/ReinforcementLearningTest.cs) |
| — | Passive-DUE-Agent | [`PassiveDUEAgent`](aima/learning/reinforcement/agent/PassiveDUEAgent.cs) | [`ReinforcementLearningExtrasTest`](aima.Tests/ReinforcementLearningExtrasTest.cs) |
| — | SARSA-Agent | [`SARSAAgent`](aima/learning/reinforcement/agent/SARSAAgent.cs) | [`ReinforcementLearningExtrasTest`](aima.Tests/ReinforcementLearningExtrasTest.cs) |
| — | N-Gram-Word-Model | [`NgramWordModel`](aima/nlp/text/TextModels.cs) | [`NaturalLanguageTest`](aima.Tests/NaturalLanguageTest.cs) |
| — | N-Gram-Char-Model | [`NgramCharModel`](aima/nlp/text/TextModels.cs) | [`NaturalLanguageTest`](aima.Tests/NaturalLanguageTest.cs) |
| — | Viterbi-Segmentation | [`ViterbiSegmentation`](aima/nlp/text/TextModels.cs) | [`NaturalLanguageTest`](aima.Tests/NaturalLanguageTest.cs) |
| — | IR-System | [`IRSystem`](aima/nlp/text/IRSystem.cs) | [`NaturalLanguageTest`](aima.Tests/NaturalLanguageTest.cs) |
| — | Shift-Decoder | [`ShiftDecoder`](aima/nlp/text/Ciphers.cs) | [`NaturalLanguageTest`](aima.Tests/NaturalLanguageTest.cs) |
| 22.1 (3e) | HITS | [`HITS`](aima/nlp/hits/HITS.cs) | [`NaturalLanguageTest`](aima.Tests/NaturalLanguageTest.cs) |
| — | Grammar | [`Grammar`](aima/nlp/parsing/Grammar.cs) | [`NaturalLanguageTest`](aima.Tests/NaturalLanguageTest.cs) |
| — | Probabilistic-Grammar | [`ProbGrammar`](aima/nlp/parsing/Grammar.cs) | [`NaturalLanguageTest`](aima.Tests/NaturalLanguageTest.cs) |
| — | Chart-Parse | [`Chart`](aima/nlp/parsing/Chart.cs) | [`NaturalLanguageTest`](aima.Tests/NaturalLanguageTest.cs) |
| — | Parsing-As-Search (A\*, beam) | [`TextParsing`](aima/nlp/parsing/TextParsing.cs) | [`NaturalLanguageTest`](aima.Tests/NaturalLanguageTest.cs) |
| 23.5 | CYK-Parse | [`CYK`](aima/nlp/parsing/CYK.cs) | [`NLPTest`](aima.Tests/NLPTest.cs) |
| 23.8 | Sentence-Tree | [`Treebank`](aima/nlp/parsing/Treebank.cs) | [`NLPTest`](aima.Tests/NLPTest.cs) |
| — | Edge-Detection | [`ImageProcessing`](aima/perception/ImageProcessing.cs) | [`PerceptionTest`](aima.Tests/PerceptionTest.cs) |
| — | Histogram-Of-Oriented-Gradients | [`ImageProcessing`](aima/perception/ImageProcessing.cs) | [`PerceptionTest`](aima.Tests/PerceptionTest.cs) |
| — | Optical-Flow (sum of squared differences) | [`ImageProcessing`](aima/perception/ImageProcessing.cs) | [`PerceptionTest`](aima.Tests/PerceptionTest.cs) |
| — | Segmentation (contours, k-means, minimum cut) | [`Segmentation`](aima/perception/Segmentation.cs) | [`PerceptionTest`](aima.Tests/PerceptionTest.cs) |
| — | ROI-Pooling | [`Segmentation`](aima/perception/Segmentation.cs) | [`PerceptionTest`](aima.Tests/PerceptionTest.cs) |
| 26.6 | Monte-Carlo-Localization | [`MonteCarloLocalization`](aima/robotics/MonteCarloLocalization.cs) | [`MonteCarloLocalizationTest`](aima.Tests/MonteCarloLocalizationTest.cs) |
| 29.1 (3e) | Powers-Of-2 | [`PowersOfTwo`](aima/util/PowersOfTwo.cs) | [`SearchExtrasTest`](aima.Tests/SearchExtrasTest.cs) |

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md). In short: every change comes with its tests, `dotnet test aima.Tests/aima.Tests.csproj` must pass, and each pull request makes one change.

## Other aimacode projects

[`aima-python`](https://github.com/aimacode/aima-python) · [`aima-java`](https://github.com/aimacode/aima-java) · [`aima-scala`](https://github.com/aimacode/aima-scala) · [`aima-julia`](https://github.com/aimacode/aima-julia) · [`aima-lisp`](https://github.com/aimacode/aima-lisp) · [`aima-javascript`](https://github.com/aimacode/aima-javascript) · [`aima-pseudocode`](https://github.com/aimacode/aima-pseudocode) · [`aima-exercises`](https://github.com/aimacode/aima-exercises) · [`aima-data`](https://github.com/aimacode/aima-data) · [`aima-glossary`](https://github.com/aimacode/aima-glossary)
