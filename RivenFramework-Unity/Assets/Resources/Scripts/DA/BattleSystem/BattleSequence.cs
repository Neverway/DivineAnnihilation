//==========================================( Neverway 2027 )=========================================================//
// Author
//  Liz M.
//
// Contributors
//
//
// Description
//====================================================================================================================//

using System;
using System.Collections.Generic;

    public enum BattleNodeStatus
    {
        Locked,
        Available,
        InProgress,
        Complete
    }

    public class BattleNode
    {
        #region====================================( Variables )======================================================//
        public string id { get; }
        public string label { get; }
        public string lane { get; private set; } = "Main";
        public string via { get; private set; } = "";
        public string note { get; private set; } = "";
        public DA_BattleAct act { get; private set; }
        public bool isEnding { get; }
        public BattleOutcome endingOutcome { get; }
        public IReadOnlyList<string> needs => needsList;

        internal readonly List<string> needsList = new();
        internal string counterKey;
        internal int counterTarget = 1;
        internal Func<bool> condition;
        #endregion

        #region====================================( Functions )======================================================//
        public BattleNode(string _id, string _label, bool _isEnding = false, BattleOutcome _endingOutcome = BattleOutcome.None)
        {
            id = _id;
            label = _label;
            isEnding = _isEnding;
            endingOutcome = _endingOutcome;
        }

        public BattleNode InLane(string _lane)
        {
            lane = _lane;
            return this;
        }

        public BattleNode Needs(params string[] _ids)
        {
            needsList.AddRange(_ids);
            return this;
        }

        public BattleNode Via(string _text)
        {
            via = _text;
            return this;
        }

        public BattleNode Via(DA_BattleAct _act)
        {
            act = _act;
            if (_act != null) via = _act.displayName;
            return this;
        }

        public BattleNode Note(string _note)
        {
            note = _note;
            return this;
        }

        public BattleNode Counts(string _key, int _target)
        {
            counterKey = _key;
            counterTarget = Math.Max(1, _target);
            return this;
        }

        public BattleNode Flag(string _key)
        {
            return Counts(_key, 1);
        }

        public BattleNode When(Func<bool> _condition)
        {
            condition = _condition;
            return this;
        }
        #endregion
    }

    public class BattleSequence
    {
        #region====================================( Variables )======================================================//
        public BattleOutcome outcome;

        private readonly BattleState state;
        private readonly List<BattleNode> nodes = new();
        private readonly Dictionary<string, BattleNode> byId = new();
        private readonly List<string> problems = new();

        public IReadOnlyList<BattleNode> Nodes => nodes;
        #endregion

        #region====================================( Functions )======================================================//
        public BattleSequence(BattleState _state)
        {
            state = _state;
        }

        #region----------------( Declaring )--------------------------------------------------------------------------//
        public BattleNode Node(string _id, string _label)
        {
            return Add(new BattleNode(_id, _label));
        }

        public BattleNode Ending(string _id, string _label, BattleOutcome _outcome)
        {
            return Add(new BattleNode(_id, _label, true, _outcome));
        }

        public void ReportProblem(string _problem)
        {
            problems.Add(_problem);
        }

        private BattleNode Add(BattleNode _node)
        {
            if (string.IsNullOrEmpty(_node.id) || byId.ContainsKey(_node.id))
            {
                problems.Add($"Duplicate or empty node id '{_node.id}'");
                return _node;
            }
            nodes.Add(_node);
            byId[_node.id] = _node;
            return _node;
        }
        #endregion

        #region----------------( Reading progress )-------------------------------------------------------------------//
        public BattleNode Get(string _id) => byId.TryGetValue(_id, out var node) ? node : null;

        public bool Has(string _id) => byId.ContainsKey(_id);

        public void Complete(string _id)
        {
            state.Set(ManualKey(_id), 1);
        }

        public bool IsComplete(string _id)
        {
            var node = Get(_id);
            return node != null && StatusOf(node) == BattleNodeStatus.Complete;
        }

        public bool IsUnlocked(string _id)
        {
            var node = Get(_id);
            return node != null && IsUnlocked(node);
        }

        public bool IsUnlocked(BattleNode _node)
        {
            foreach (var id in _node.needs)
            {
                var need = Get(id);
                if (need == null || !IsDone(need)) return false;
            }
            return true;
        }

        public BattleNodeStatus StatusOf(BattleNode _node)
        {
            if (IsDone(_node)) return BattleNodeStatus.Complete;
            if (_node.isEnding && outcome != BattleOutcome.None) return BattleNodeStatus.Locked;
            if (!IsUnlocked(_node)) return BattleNodeStatus.Locked;
            return ProgressOf(_node).current > 0 ? BattleNodeStatus.InProgress : BattleNodeStatus.Available;
        }

        public (int current, int target) ProgressOf(BattleNode _node)
        {
            if (_node.isEnding) return (outcome == _node.endingOutcome ? 1 : 0, 1);

            if (_node.condition != null)
            {
                try { return (_node.condition() ? 1 : 0, 1); }
                catch (Exception) { return (0, 1); }
            }

            var key = _node.counterKey ?? ManualKey(_node.id);
            var target = _node.counterKey != null ? _node.counterTarget : 1;
            return (Math.Min(state.Get(key), target), target);
        }

        private bool IsDone(BattleNode _node)
        {
            var (current, target) = ProgressOf(_node);
            return current >= target;
        }

        private static string ManualKey(string _id) => "node:" + _id;
        #endregion

        #region----------------( Layout and checking )----------------------------------------------------------------//
        public List<string> Lanes()
        {
            var lanes = new List<string>();
            foreach (var node in nodes)
                if (!lanes.Contains(node.lane)) lanes.Add(node.lane);
            return lanes;
        }

        public Dictionary<BattleNode, int> ComputeColumns()
        {
            var columns = new Dictionary<BattleNode, int>();
            var visiting = new HashSet<BattleNode>();

            int DepthOf(BattleNode _node)
            {
                if (columns.TryGetValue(_node, out var known)) return known;
                if (!visiting.Add(_node)) return 0;
                var depth = 0;
                foreach (var id in _node.needs)
                    if (byId.TryGetValue(id, out var need)) depth = Math.Max(depth, DepthOf(need) + 1);
                visiting.Remove(_node);
                columns[_node] = depth;
                return depth;
            }

            var deepest = -1;
            foreach (var node in nodes)
                if (!node.isEnding) deepest = Math.Max(deepest, DepthOf(node));
            foreach (var node in nodes)
                if (node.isEnding) columns[node] = deepest + 1;
            return columns;
        }

        public List<string> Validate()
        {
            var found = new List<string>(problems);

            foreach (var node in nodes)
                foreach (var id in node.needs)
                    if (!byId.ContainsKey(id)) found.Add($"'{node.id}' needs '{id}', which doesn't exist");

            var onPath = new HashSet<BattleNode>();
            var finished = new HashSet<BattleNode>();
            bool Loops(BattleNode _node)
            {
                if (finished.Contains(_node)) return false;
                if (!onPath.Add(_node)) return true;
                foreach (var id in _node.needs)
                    if (byId.TryGetValue(id, out var need) && Loops(need)) return true;
                onPath.Remove(_node);
                finished.Add(_node);
                return false;
            }
            foreach (var node in nodes)
                if (Loops(node)) { found.Add($"'{node.id}' is part of a loop of needs"); break; }

            return found;
        }
        #endregion
        #endregion
    }
