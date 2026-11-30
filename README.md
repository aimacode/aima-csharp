# `aima-csharp` [![test](https://github.com/aimacode/aima-csharp/actions/workflows/test.yml/badge.svg)](https://github.com/aimacode/aima-csharp/actions/workflows/test.yml)

C# code for the book *[Artificial Intelligence: A Modern Approach](https://aima.cs.berkeley.edu)*. You can use this in conjunction with a course on AI, or for study on your own.

## Index of Implemented Algorithms

Here is a table of algorithms, the figure, name of the code in the book, and the file where they are implemented in the code. This chart was made for the third edition of the book and needs to be updated for the upcoming fourth edition. Empty implementations are a good place for contributors to look for an issue. The [aima-pseudocode](https://github.com/aimacode/aima-pseudocode) project describes all the algorithms from the book.

|Fig|Page|Name (in book)|Code|
| -------- |:--------:| :-----| :----- |
|2|34|Environment|[Environment](/aima-csharp/agent/Environment.cs)|
|2.1|35|Agent|[Agent](/aima-csharp/agent/Agent.cs)|
|2||Random-Agent-Program|[RandomAgentProgram](/aima-csharp/agent/impl/aprog/RandomAgentProgram.cs)|
|2||Random-Vacuum-Agent|[RandomVacuumAgent](/aima-csharp/environment/vacuum/RandomVacuumAgent.cs)|
|2.3|36|Table-Driven-Vacuum-Agent|[TableDrivenVacuumAgent](/aima-csharp/environment/vacuum/TableDrivenVacuumAgent.cs)|
|2.7|47|Table-Driven-Agent|[TableDrivenAgentProgram](/aima-csharp/agent/impl/aprog/TableDrivenAgentProgram.cs)|
|2.8|48|Reflex-Vacuum-Agent|[ReflexVacuumAgent](/aima-csharp/environment/vacuum/ReflexVacuumAgent.cs)|
|2.10|49|Simple-Reflex-Agent|[SimpleReflexAgentProgram](/aima-csharp/agent/impl/aprog/SimpleReflexAgentProgram.cs)|
|2.12|51|Model-Based-Reflex-Agent|[ModelBasedReflexAgentProgram](/aima-csharp/agent/impl/aprog/ModelBasedReflexAgentProgram.cs)|
|2||Model-Based-Vacuum-Agent|[ModelBasedVacuumAgent](/aima-csharp/environment/vacuum/ModelBasedVacuumAgent.cs)|
|3|66|Problem|
|3.1|67|Simple-Problem-Solving-Agent|[SimpleProblemSolvingAgent](/aima-csharp/search/framework/SimpleProblemSolvingAgent.cs)|
|3.2|68|Romania|[SimplifiedRoadMapOfPartOfRomania](/aima-csharp/environment/map/SimplifiedRoadMapOfPartOfRomania.cs)|
|3.7|77|Tree-Search|[TreeSearch](/aima-csharp/search/framework/qsearch/TreeSearch.cs)|
|3.7|77|Graph-Search|[GraphSearch](/aima-csharp/search/framework/qsearch/GraphSearch.cs)|
|3.10|79|Node|[Node](/aima-csharp/search/framework/Node.cs)|
|3.11|82|Breadth-First-Search|[BreadthFirstSearch](/aima-csharp/search/uninformed/BreadthFirstSearch.cs)|
|3.14|84|Uniform-Cost-Search|[UniformCostSearch](/aima-csharp/search/uninformed/UniformCostSearch.cs)|
|3|85|Depth-First-Search|[DepthFirstSearch](/aima-csharp/search/uninformed/DepthFirstSearch.cs)|
|3.17|88|Depth-Limited-Search|[DepthLimitedSearch](/aima-csharp/search/uninformed/DepthLimitedSearch.cs)|
|3.18|89|Iterative-Deepening-Search|[IterativeDeepeningSearch](/aima-csharp/search/uninformed/IterativeDeepeningSearch.cs)|
|3|90|Bidirectional-Search|[BidirectionalBestFirstSearch](/aima-csharp/search/uninformed/BidirectionalBestFirstSearch.cs)|
|3|92|Best-First-Search|[BestFirstSearch](/aima-csharp/search/informed/BestFirstSearch.cs)|
|3|92|Greedy-Best-First-Search|[GreedyBestFirstSearch](/aima-csharp/search/informed/GreedyBestFirstSearch.cs)|
|3|93|A\* Search|[AStarSearch](/aima-csharp/search/informed/AStarSearch.cs)|
|3||Iterative-Deepening-A\*-Search|[IterativeDeepeningAStarSearch](/aima-csharp/search/informed/IterativeDeepeningAStarSearch.cs)|
|3.26|99|Recursive-Best-First-Search|[RecursiveBestFirstSearch](/aima-csharp/search/informed/RecursiveBestFirstSearch.cs)|
|3|101|SMA\*|[SMAStarSearch](/aima-csharp/search/informed/SMAStarSearch.cs)|
|3||Grid-Problem|[GridProblem](/aima-csharp/environment/grid/GridProblem.cs)|
|3||Pour-Problem|[PourProblem](/aima-csharp/environment/pour/PourProblem.cs)|
|3||Traveling-Salesman-Problem|[TravelingSalesmanProblem](/aima-csharp/environment/tsp/TravelingSalesmanProblem.cs)|
|4.2|122|Hill-Climbing|[HillClimbingSearch](/aima-csharp/search/Local/HillClimbingSearch.cs)|
|4||Stochastic-Hill-Climbing|[StochasticHillClimbingSearch](/aima-csharp/search/Local/StochasticHillClimbingSearch.cs)|
|4||First-Choice-Hill-Climbing|[FirstChoiceHillClimbingSearch](/aima-csharp/search/Local/FirstChoiceHillClimbingSearch.cs)|
|4||Random-Restart-Hill-Climbing|[RandomRestartHillClimbingSearch](/aima-csharp/search/Local/RandomRestartHillClimbingSearch.cs)|
|4||Peak-Finding-Problem|[PeakFindingProblem](/aima-csharp/environment/grid/PeakFindingProblem.cs)|
|4.5|126|Simulated-Annealing|[SimulatedAnnealingSearch](/aima-csharp/search/Local/SimulatedAnnealingSearch.cs)|
|4||Local-Beam-Search|[LocalBeamSearch](/aima-csharp/search/Local/LocalBeamSearch.cs)|
|4.8|129|Genetic-Algorithm|[GeneticAlgorithm](/aima-csharp/search/Local/GeneticAlgorithm.cs)|
|4.11|136|And-Or-Graph-Search|[AndOrSearch](/aima-csharp/search/nondeterministic/AndOrSearch.cs)|
|4|147|Online-Search-Problem|[OnlineSearchProblem](/aima-csharp/search/online/OnlineSearchProblem.cs)|
|4.21|150|Online-DFS-Agent|[OnlineDFSAgent](/aima-csharp/search/online/OnlineDFSAgent.cs)|
|4.24|152|LRTA\*-Agent|[LRTAStarAgent](/aima-csharp/search/online/LRTAStarAgent.cs)|
|5.3|166|Minimax-Decision|[MinimaxSearch](/aima-csharp/search/adversarial/MinimaxSearch.cs)|
|5.7|170|Alpha-Beta-Search|[AlphaBetaSearch](/aima-csharp/search/adversarial/AlphaBetaSearch.cs)|
|5||Alpha-Beta-Cutoff-Search|[AlphaBetaCutoffSearch](/aima-csharp/search/adversarial/AlphaBetaCutoffSearch.cs)|
|5||Stochastic-Game|[StochasticGame](/aima-csharp/search/adversarial/StochasticGame.cs)|
|5||Expectiminimax|[ExpectiminimaxSearch](/aima-csharp/search/adversarial/ExpectiminimaxSearch.cs)|
|5||Random-Player|[RandomPlayer](/aima-csharp/search/adversarial/RandomPlayer.cs)|
|5||Play-Game|[GamePlay](/aima-csharp/search/adversarial/GamePlay.cs)|
|5.11 (4e)||Monte-Carlo-Tree-Search|[MonteCarloTreeSearch](/aima-csharp/search/adversarial/MonteCarloTreeSearch.cs)|
|6|202|CSP|[CSP](/aima-csharp/search/csp/CSP.cs)|
|6.1|204|Map-CSP|[MapCSP](/aima-csharp/search/csp/examples/MapCSP.cs)|
|6.2||Cryptarithmetic|[NaryCSPExamples](/aima-csharp/search/csp/examples/NaryCSPExamples.cs)|
|6||Map-Coloring-CSP|[MapColoringCSP](/aima-csharp/search/csp/examples/MapColoringCSP.cs)|
|6.3|209|AC-3|[AC3Strategy](/aima-csharp/search/csp/solver/inference/AC3Strategy.cs)|
|6.3||AC-3b|[AC3bStrategy](/aima-csharp/search/csp/solver/inference/AC3bStrategy.cs)|
|6||AC-4|[AC4Strategy](/aima-csharp/search/csp/solver/inference/AC4Strategy.cs)|
|6||Arc-Heuristics (dom_j_up)|[ArcHeuristic](/aima-csharp/search/csp/solver/inference/ArcHeuristic.cs)|
|6.5|215|Backtracking-Search|[AbstractBacktrackingSolver](/aima-csharp/search/csp/solver/AbstractBacktrackingSolver.cs)|
|6.8|221|Min-Conflicts|[MinConflictsSolver](/aima-csharp/search/csp/solver/MinConflictsSolver.cs)|
|6.11|224|Tree-CSP-Solver|[TreeCspSolver](/aima-csharp/search/csp/solver/TreeCspSolver.cs)|
|6||N-ary-CSP|[NaryCSP](/aima-csharp/search/csp/NaryCSP.cs)|
|6||N-ary-Constraint|[NaryConstraint](/aima-csharp/search/csp/NaryConstraint.cs)|
|6||AC-Solver (GAC, domain splitting)|[ACSolver](/aima-csharp/search/csp/solver/ACSolver.cs)|
|6||AC-Search-Solver|[ACSearchSolver](/aima-csharp/search/csp/solver/ACSearchSolver.cs)|
|6||GAC-Heuristics (sat_up)|[GacHeuristic](/aima-csharp/search/csp/solver/GacHeuristic.cs)|
|6||Sudoku|[SudokuCSP](/aima-csharp/search/csp/examples/SudokuCSP.cs)|
|6||Zebra|[ZebraCSP](/aima-csharp/search/csp/examples/ZebraCSP.cs)|
|6||Crossword|[CrosswordCSP](/aima-csharp/search/csp/examples/CrosswordCSP.cs)|
|6||Kakuro|[KakuroCSP](/aima-csharp/search/csp/examples/KakuroCSP.cs)|
|7|235|Knowledge-Base|[KnowledgeBase](/aima-csharp/logic/propositional/kb/KnowledgeBase.cs)|
|7.1|236|KB-Agent|[KBAgent](/aima-csharp/logic/propositional/agent/KBAgent.cs)|
|7.7|244|Propositional-Logic-Sentence|[Sentence](/aima-csharp/logic/propositional/parsing/ast/Sentence.cs)|
|7.10|248|TT-Entails|[TTEntails](/aima-csharp/logic/propositional/inference/TTEntails.cs)|
|7|253|Convert-to-CNF|[ConvertToCNF](/aima-csharp/logic/propositional/transformations/ConvertToCNF.cs)|
|7.12|255|PL-Resolution|[PLResolution](/aima-csharp/logic/propositional/inference/PLResolution.cs)|
|7.15|258|PL-FC-Entails?|[PLFCEntails](/aima-csharp/logic/propositional/inference/PLFCEntails.cs)|
|7.17|261|DPLL-Satisfiable?|[DPLL](/aima-csharp/logic/propositional/inference/DPLL.cs)|
|7.17|261|DPLL branching heuristics (MOMS, MOMSF, POSIT, ZM, DLIS, DLCS, JW, JW2)|[BranchingHeuristics](/aima-csharp/logic/propositional/inference/BranchingHeuristic.cs)|
|7|263|CDCL|[CDCL](/aima-csharp/logic/propositional/inference/CDCL.cs)|
|7|263|Two-Watched-Literals|[TwoWLClauseDatabase](/aima-csharp/logic/propositional/inference/TwoWLClauseDatabase.cs)|
|7|263|Restart strategies (Luby, Glucose)|[RestartStrategies](/aima-csharp/logic/propositional/inference/RestartStrategy.cs)|
|7.18|263|WalkSAT|[WalkSAT](/aima-csharp/logic/propositional/inference/WalkSAT.cs)|
|7|264|Map-Coloring-SAT|[MapColoringSAT](/aima-csharp/logic/propositional/inference/MapColoringSAT.cs)|
|7.20|270|Hybrid-Wumpus-Agent|[HybridWumpusAgent](/aima-csharp/environment/wumpusworld/HybridWumpusAgent.cs)|
|7.22|272|SATPlan|[SATPlan](/aima-csharp/logic/propositional/inference/SATPlan.cs)|
|9|323|Subst|
|9.1|328|Unify|[Unifier](/aima-csharp/logic/fol/Unifier.cs)|
|9.1|328|Unify (Martelli-Montanari)|[MartelliMontanariUnifier](/aima-csharp/logic/fol/MartelliMontanariUnifier.cs)|
|9.3|332|FOL-FC-Ask|[FOLFCAsk](/aima-csharp/logic/fol/inference/FOLFCAsk.cs)|
|9.3|332|FOL-BC-Ask|[FOLBCAsk](/aima-csharp/logic/fol/inference/FOLBCAsk.cs)|
|9.8|341|Append|[Append](/aima-csharp/logic/fol/inference/compiled/Append.cs)|
|9|345|CNF|[CNFConverter](/aima-csharp/logic/fol/CNFConverter.cs)|
|9|347|Resolution|[FOLTFMResolution](/aima-csharp/logic/fol/inference/FOLTFMResolution.cs)|
|9|354|Demodulation|[Demodulation](/aima-csharp/logic/fol/inference/Demodulation.cs)|
|9|354|Paramodulation|[Paramodulation](/aima-csharp/logic/fol/inference/Paramodulation.cs)|
|9|345|Subsumption|[SubsumptionElimination](/aima-csharp/logic/fol/SubsumptionElimination.cs)|
|10.1|369|Air-Cargo-Transport-Problem|[PlanningProblemFactory](/aima-csharp/logic/planning/PlanningProblemFactory.cs)|
|10.2|370|Spare-Tire-Problem|[PlanningProblemFactory](/aima-csharp/logic/planning/PlanningProblemFactory.cs)|
|10.3|371|Blocks-World|[PlanningProblemFactory](/aima-csharp/logic/planning/PlanningProblemFactory.cs)|
|10.7|380|Have-Cake-And-Eat-Cake-Too-Problem|[PlanningProblemFactory](/aima-csharp/logic/planning/PlanningProblemFactory.cs)|
|10||Forward-State-Space-Search|[ForwardPlan](/aima-csharp/logic/planning/ForwardPlan.cs)|
|10||Backward-State-Space-Search|[BackwardPlan](/aima-csharp/logic/planning/BackwardPlan.cs)|
|10||Planning-Graph|[PlanningGraph](/aima-csharp/logic/planning/PlanningGraph.cs)|
|10.9|383|Graphplan|[GraphPlan](/aima-csharp/logic/planning/GraphPlan.cs)|
|10||Linearize|[Linearize](/aima-csharp/logic/planning/Linearize.cs)|
|10.13||Partial-Order-Planner|[PartialOrderPlanner](/aima-csharp/logic/planning/PartialOrderPlanner.cs)|
|10||SATPlan (planning problem)|[SATPlanner](/aima-csharp/logic/planning/SATPlanner.cs)|
|10||CSPlan|[CSPlan](/aima-csharp/logic/planning/CSPlan.cs)|
|11.1|402|Job-Shop-Scheduling-Problem|[JobShopSchedulingProblem](/aima-csharp/logic/planning/scheduling/JobShopSchedulingProblem.cs)|
|11.4|407|Refinement-High-Level-Actions|[HighLevelAction](/aima-csharp/logic/planning/hierarchicalsearch/HighLevelAction.cs)|
|11.5|409|Hierarchical-Search|[HierarchicalSearchAlgorithm](/aima-csharp/logic/planning/hierarchicalsearch/HierarchicalSearchAlgorithm.cs)|
|11.8|414|Angelic-Search|[AngelicSearchAlgorithm](/aima-csharp/logic/planning/hierarchicalsearch/AngelicSearchAlgorithm.cs)|
|11.10||Doubles-Tennis-Problem|[PlanningProblemFactory](/aima-csharp/logic/planning/PlanningProblemFactory.cs)|
|13.1|484|DT-Agent|[DTAgent](/aima-csharp/agent/DTAgent.cs)|
|13|484|Probability-Model|
|13|487|Probability-Distribution|[ProbabilityTable](/aima-csharp/probability/util/ProbabilityTable.cs)|
|13|490|Full-Joint-Distribution|[FullJointDistribution](/aima-csharp/probability/full/FullJointDistribution.cs)|
|14|510|Bayesian-Network|
|14.9|525|Enumeration-Ask|[EnumerationAsk](/aima-csharp/probability/bayes/exact/EnumerationAsk.cs)|
|14.11|528|Elimination-Ask|[EliminationAsk](/aima-csharp/probability/bayes/exact/EliminationAsk.cs)|
|14.13|531|Prior-Sample|[PriorSample](/aima-csharp/probability/bayes/approx/PriorSample.cs)|
|14.14|533|Rejection-Sampling|[RejectionSampling](/aima-csharp/probability/bayes/approx/RejectionSampling.cs)|
|14.15|534|Likelihood-Weighting|[LikelihoodWeighting](/aima-csharp/probability/bayes/approx/LikelihoodWeighting.cs)|
|14.16|537|Gibbs-Ask|
|14|510|Bayesian Network|[BayesNet](/aima-csharp/probability/bayes/impl/BayesNet.cs)|
|14||Hybrid-Bayesian-Network|[ContinuousBayesNode](/aima-csharp/probability/bayes/hybrid/ContinuousBayesNode.cs)|
|14||Read-BIF|[BIFReader](/aima-csharp/probability/bayes/BIFReader.cs)|
|14.16|537|GIBBS-Ask|[GibbsAsk](/aima-csharp/probability/bayes/approx/GibbsAsk.cs)|
|15.4|576|Forward-Backward|[HMMForwardBackward](/aima-csharp/probability/hmm/exact/HMMForwardBackward.cs)|
|15|578|Hidden-Markov-Model|
|15.6|580|Fixed-Lag-Smoothing|[FixedLagSmoothing](/aima-csharp/probability/hmm/exact/FixedLagSmoothing.cs)|
|15||Viterbi|[Viterbi](/aima-csharp/probability/hmm/exact/Viterbi.cs)|
|15||Kalman-Filter|[KalmanFilter](/aima-csharp/probability/kalman/KalmanFilter.cs)|
|15||DBN-Unrolling|[DBNUnrolling](/aima-csharp/probability/bayes/exact/DBNUnrolling.cs)|
|15|590|Dynamic-Bayesian-Network|
|15.17|598|Particle-Filtering|[ParticleFiltering](/aima-csharp/probability/bayes/approx/ParticleFiltering.cs)|
|15|578|Hidden Markov Model|[HMM](/aima-csharp/probability/hmm/impl/HMM.cs)|
|15|590|Dynamic Bayesian Network|[DynamicBayesNet](/aima-csharp/probability/bayes/impl/DynamicBayesNet.cs)|
|15.5 (4e)||OUPM|[CitationWorld](/aima-csharp/probability/programming/CitationWorld.cs)|
|15.6 (4e)||Net-Visa|[SeismicWorld](/aima-csharp/probability/programming/SeismicWorld.cs)|
|15.9 (4e)||Radar|[RadarWorld](/aima-csharp/probability/programming/RadarWorld.cs)|
|15.11 (4e)||Generate-Image|[GenerateImage](/aima-csharp/probability/programming/GenerateImage.cs)|
|15.15 (4e)||Generate-Markov-Letters|[GenerateMarkovLetters](/aima-csharp/probability/programming/GenerateMarkovLetters.cs)|
|16.9|632|Information-Gathering-Agent|[InformationGatheringAgent](/aima-csharp/probability/InformationGatheringAgent.cs)|
|17|647|Markov-Decision-Process|
|17|647|Markov Decision Process|[MDP](/aima-csharp/probability/mdp/impl/MDP.cs)|
|17.4|653|Value-Iteration|[ValueIteration](/aima-csharp/probability/mdp/search/ValueIteration.cs)|
|17.7|657|Policy-Iteration|[PolicyIteration](/aima-csharp/probability/mdp/search/PolicyIteration.cs)|
|17.9|663|POMDP-Value-Iteration|[POMDPValueIteration](/aima-csharp/probability/mdp/search/POMDPValueIteration.cs)|
|17||Dynamic-Decision-Network|[DynamicDecisionNetwork](/aima-csharp/probability/mdp/search/DynamicDecisionNetwork.cs)|
|18.2 (4e)||Iterated-Dominance|[NormalFormGame](/aima-csharp/gametheory/NormalFormGame.cs)|
|18.2 (4e)||Pure-Nash-Equilibria|[NormalFormGame](/aima-csharp/gametheory/NormalFormGame.cs)|
|18.2 (4e)||Zero-Sum-Game (LP)|[NormalFormGame](/aima-csharp/gametheory/NormalFormGame.cs)|
|18.3 (4e)||Shapley-Value|[CooperativeGame](/aima-csharp/gametheory/CooperativeGame.cs)|
|18.3 (4e)||Core|[CooperativeGame](/aima-csharp/gametheory/CooperativeGame.cs)|
|18.4 (4e)||Voting (plurality, Borda, Condorcet)|[SocialChoice](/aima-csharp/gametheory/SocialChoice.cs)|
|18.4 (4e)||Vickrey-Auction|[Mechanisms](/aima-csharp/gametheory/Mechanisms.cs)|
|18.4.1 (4e)||Contract-Net-Protocol|[Mechanisms](/aima-csharp/gametheory/Mechanisms.cs)|
|18.4.4 (4e)||Alternating-Offers-Bargaining|[Mechanisms](/aima-csharp/gametheory/Mechanisms.cs)|
|18.5|702|Decision-Tree-Learning|[DecisionTreeLearner](/aima-csharp/learning/learners/DecisionTreeLearner.cs)|
|18.8|710|Cross-Validation-Wrapper|[CrossValidation](/aima-csharp/learning/inductive/CrossValidation.cs)|
|18.11|717|Decision-List-Learning|[DecisionListLearner](/aima-csharp/learning/learners/DecisionListLearner.cs)|
|18.24|734|Back-Prop-Learning|[NeuralNetworkLearner](/aima-csharp/learning/neural/NeuralNetworkLearner.cs)|
|18.34|751|AdaBoost|[AdaBoostLearner](/aima-csharp/learning/learners/AdaBoostLearner.cs)|
|18||K-Nearest-Neighbors|[KNearestNeighborsLearner](/aima-csharp/learning/numeric/KNearestNeighborsLearner.cs)|
|18||Linear-Regression|[LinearRegression](/aima-csharp/learning/numeric/LinearRegression.cs)|
|18||Logistic-Regression|[LogisticRegression](/aima-csharp/learning/numeric/LinearRegression.cs)|
|18||Perceptron|[PerceptronLearner](/aima-csharp/learning/neural/NeuralNetworkLearner.cs)|
|18||Support-Vector-Machine (SMO)|[SVC](/aima-csharp/learning/numeric/SupportVectorMachine.cs)|
|18||Support-Vector-Regression|[SVR](/aima-csharp/learning/numeric/SupportVectorMachine.cs)|
|18||Ensemble-Learning|[EnsembleLearner](/aima-csharp/learning/learners/EnsembleLearner.cs)|
|18||Random-Forest|[RandomForestLearner](/aima-csharp/learning/learners/EnsembleLearner.cs)|
|18||Weighted-Replicate|[ReplicatedWeightedLearner](/aima-csharp/learning/learners/EnsembleLearner.cs)|
|19.2|771|Current-Best-Learning|[CurrentBestLearning](/aima-csharp/learning/knowledge/CurrentBestLearning.cs)|
|19.3|773|Version-Space-Learning|[VersionSpaceLearning](/aima-csharp/learning/knowledge/VersionSpaceLearning.cs)|
|19.8|786|Minimal-Consistent-Det|[MinimalConsistentDet](/aima-csharp/learning/knowledge/VersionSpaceLearning.cs)|
|19.12|793|FOIL|[FOILContainer](/aima-csharp/learning/knowledge/FOIL.cs)|
|20||Naive-Bayes|[NaiveBayesLearner](/aima-csharp/learning/learners/NaiveBayesLearner.cs)|
|20||Gaussian-Naive-Bayes|[GaussianNaiveBayesLearner](/aima-csharp/learning/numeric/GaussianNaiveBayesLearner.cs)|
|20||Counting-Probability-Distribution|[CountingProbDist](/aima-csharp/probability/util/CountingProbDist.cs)|
|20||EM (Mixture of Gaussians)|[GaussianMixtureEM](/aima-csharp/learning/unsupervised/GaussianMixtureEM.cs)|
|20||EM (Bayes net hidden variable)|[NaiveBayesEM](/aima-csharp/learning/unsupervised/GaussianMixtureEM.cs)|
|20||Baum-Welch|[BaumWelch](/aima-csharp/probability/hmm/learning/BaumWelch.cs)|
|21.1 (4e)||Dense-Network (back-propagation)|[DenseNetwork](/aima-csharp/learning/deep/DenseNetwork.cs)|
|21 (4e)||Stochastic-Gradient-Descent|[StochasticGradientDescent](/aima-csharp/learning/deep/DenseNetwork.cs)|
|21 (4e)||Adam|[Adam](/aima-csharp/learning/deep/DenseNetwork.cs)|
|21.3 (4e)||Convolution, Pooling, Batch-Normalization|[ConvLayer1D](/aima-csharp/learning/deep/Layers.cs)|
|21.2|834|Passive-ADP-Agent|[PassiveADPAgent](/aima-csharp/learning/reinforcement/agent/PassiveADPAgent.cs)|
|21.4|837|Passive-TD-Agent|[PassiveTDAgent](/aima-csharp/learning/reinforcement/agent/PassiveTDAgent.cs)|
|21.8|844|Q-Learning-Agent|[QLearningAgent](/aima-csharp/learning/reinforcement/agent/QLearningAgent.cs)|
|21||Passive-DUE-Agent|[PassiveDUEAgent](/aima-csharp/learning/reinforcement/agent/PassiveDUEAgent.cs)|
|21||SARSA-Agent|[SARSAAgent](/aima-csharp/learning/reinforcement/agent/SARSAAgent.cs)|
|22||N-Gram-Word-Model|[NgramWordModel](/aima-csharp/nlp/text/TextModels.cs)|
|22||N-Gram-Char-Model|[NgramCharModel](/aima-csharp/nlp/text/TextModels.cs)|
|22||Viterbi-Segmentation|[ViterbiSegmentation](/aima-csharp/nlp/text/TextModels.cs)|
|22||IR-System|[IRSystem](/aima-csharp/nlp/text/IRSystem.cs)|
|22||Shift-Decoder|[ShiftDecoder](/aima-csharp/nlp/text/Ciphers.cs)|
|22.1|871|HITS|[HITS](/aima-csharp/nlp/hits/HITS.cs)|
|22||Grammar|[Grammar](/aima-csharp/nlp/parsing/Grammar.cs)|
|23||Probabilistic-Grammar|[ProbGrammar](/aima-csharp/nlp/parsing/Grammar.cs)|
|22||Chart-Parse|[Chart](/aima-csharp/nlp/parsing/Chart.cs)|
|23||Parsing-As-Search (A*, beam)|[TextParsing](/aima-csharp/nlp/parsing/TextParsing.cs)|
|23.5|894|CYK-Parse|[CYK](/aima-csharp/nlp/parsing/CYK.cs)|
|23.6|895|Sentence-Tree|[Treebank](/aima-csharp/nlp/parsing/Treebank.cs)|
|24||Edge-Detection|[ImageProcessing](/aima-csharp/perception/ImageProcessing.cs)|
|24||Histogram-Of-Oriented-Gradients|[ImageProcessing](/aima-csharp/perception/ImageProcessing.cs)|
|24||Optical-Flow (sum of squared differences)|[ImageProcessing](/aima-csharp/perception/ImageProcessing.cs)|
|24||Segmentation (contours, k-means, minimum cut)|[Segmentation](/aima-csharp/perception/Segmentation.cs)|
|24||ROI-Pooling|[Segmentation](/aima-csharp/perception/Segmentation.cs)|
|25.9|982|Monte-Carlo-Localization|[MonteCarloLocalization](/aima-csharp/robotics/MonteCarloLocalization.cs)|
|29.1||Powers-Of-2|[PowersOfTwo](/aima-csharp/util/PowersOfTwo.cs)|

# Index of data structures

Here is a table of the implemented data structures, the figure, name of the implementation in the repository, and the file where they are implemented.

| **Figure** | **Name (in repository)** | **File** |
|:-----------|:-------------------------|:---------|
| 3.2    | romania_map              | |
| 4.9    | vacumm_world             | |
| 4.23   | one_dim_state_space      | [OneDimStateSpace](/aima-csharp/environment/onedim/OneDimStateSpace.cs) |
| 6.1    | australia_map            | |
| 7.13   | wumpus_world_inference   | |
| 7.16   | horn_clauses_KB          | |
| 17.1   | sequential_decision_environment | [CellWorldFactory](/aima-csharp/environment/cellworld/CellWorldFactory.cs) |
| 18.2   | waiting_decision_tree    | |

## Other aimacode projects

[`aima-python`](https://github.com/aimacode/aima-python) · [`aima-java`](https://github.com/aimacode/aima-java) · [`aima-scala`](https://github.com/aimacode/aima-scala) · [`aima-julia`](https://github.com/aimacode/aima-julia) · [`aima-lisp`](https://github.com/aimacode/aima-lisp) · [`aima-javascript`](https://github.com/aimacode/aima-javascript) · [`aima-pseudocode`](https://github.com/aimacode/aima-pseudocode) · [`aima-exercises`](https://github.com/aimacode/aima-exercises) · [`aima-data`](https://github.com/aimacode/aima-data) · [`aima-glossary`](https://github.com/aimacode/aima-glossary)
