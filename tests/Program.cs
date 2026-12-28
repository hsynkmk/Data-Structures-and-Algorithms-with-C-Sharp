// Checks the code of the chapters: many small random inputs, compared with a brute force or a .NET type.
// The code under test is in Snippets.g.cs, which tests/extract.py creates from the chapters.
// C0304.P2 means: module 03, chapter 04, exercise 2 (I1, I2, … are the blocks before the exercises).
// Usage: python tests/extract.py && dotnet run --project tests

using System.Collections;
using Tree = C0201.I1;

const int Inf = int.MaxValue;
var random = new Random(12345);
int checks = 0, failures = 0;

// ---------- Helpers ----------

void Check(string name, Action body, int runs = 400) {
    checks++;
    try { for (int i = 0; i < runs; i++) body(); }
    catch (Exception e) { failures++; Console.WriteLine($"FAIL {name}: {e.GetType().Name}: {e.Message}"); }
}
void Once(string name, Action body) => Check(name, body, 1);
void Equal(object actual, object expected, params object[] input) {
    if (Text(actual) != Text(expected))
        throw new Exception($"got {Text(actual)}, expected {Text(expected)}, input {Text(input)}");
}
string Text(object o) => o switch {
    null => "null",
    string s => $"\"{s}\"",
    ListNode l => Text(Values(l)),
    IEnumerable e => "[" + string.Join(",", e.Cast<object>().Select(Text)) + "]",
    _ => o.ToString()
};
string AsSet(IEnumerable<IEnumerable<int>> sets) =>        // the order of and inside the sets doesn't matter
    string.Join("|", sets.Select(s => string.Join(",", s.Order())).Order(StringComparer.Ordinal));

int Next(int lo, int hi) => random.Next(lo, hi + 1);       // both ends included
int[] Ints(int minLength, int maxLength, int lo, int hi) =>
    Enumerable.Range(0, Next(minLength, maxLength)).Select(_ => Next(lo, hi)).ToArray();
string Letters(int minLength, int maxLength, string alphabet = "ab") =>
    new(Enumerable.Range(0, Next(minLength, maxLength)).Select(_ => alphabet[random.Next(alphabet.Length)]).ToArray());
int[] Copy(int[] a) => (int[])a.Clone();
int[] Sorted(int[] a) => a.Order().ToArray();
int[][] Grid(int lo, int hi) {
    int cols = Next(1, 4);
    return Enumerable.Range(0, Next(1, 4)).Select(_ => Ints(cols, cols, lo, hi)).ToArray();
}
char[][] CharGrid(string alphabet) => Grid(0, alphabet.Length - 1).Select(r => r.Select(x => alphabet[x]).ToArray()).ToArray();
IEnumerable<(int r, int c)> Around(int r, int c, int rows, int cols) =>
    new[] { (r + 1, c), (r - 1, c), (r, c + 1), (r, c - 1) }.Where(p => p.Item1 >= 0 && p.Item2 >= 0 && p.Item1 < rows && p.Item2 < cols);

ListNode List(IEnumerable<int> values) => values.Reverse().Aggregate((ListNode)null, (next, x) => new ListNode(x, next));
List<int> Values(ListNode l) { var r = new List<int>(); for (; l != null; l = l.next) r.Add(l.val); return r; }
C0103.I1.Node<int> Chain(IEnumerable<int> values) =>
    values.Reverse().Aggregate((C0103.I1.Node<int>)null, (next, x) => new C0103.I1.Node<int>(x) { Next = next });
List<int> ChainValues(C0103.I1.Node<int> n) { var r = new List<int>(); for (; n != null; n = n.Next) r.Add(n.Data); return r; }

// Every subset / contiguous part, straight from the definition
IEnumerable<int[]> Subsets(int[] a) =>
    Enumerable.Range(0, 1 << a.Length).Select(mask => a.Where((_, i) => (mask >> i & 1) == 1).ToArray());
IEnumerable<int[]> Parts(int[] a) =>
    from i in Enumerable.Range(0, a.Length) from j in Enumerable.Range(i, a.Length - i) select a[i..(j + 1)];
IEnumerable<int[]> Orders(int[] a) =>
    a.Length == 0 ? [[]] : a.SelectMany((x, i) => Orders([.. a[..i], .. a[(i + 1)..]]).Select(rest => (int[])[x, .. rest]));

// Random binary tree and random edges
TreeNode RandomTree(int size) {
    if (size == 0) return null;
    int left = random.Next(size);
    return new TreeNode(Next(0, 9)) { Left = RandomTree(left), Right = RandomTree(size - 1 - left) };
}
void InOrder(TreeNode n, List<int> r) { if (n != null) { InOrder(n.Left, r); r.Add(n.Val); InOrder(n.Right, r); } }
List<int> InOrderOf(TreeNode n) { var r = new List<int>(); InOrder(n, r); return r; }
int Depth(TreeNode n) => n == null ? 0 : 1 + Math.Max(Depth(n.Left), Depth(n.Right));
List<List<int>> Levels(TreeNode root) {
    var r = new List<List<int>>();
    void Go(TreeNode n, int d) {
        if (n == null) return;
        if (r.Count == d) r.Add([]);
        r[d].Add(n.Val); Go(n.Left, d + 1); Go(n.Right, d + 1);
    }
    Go(root, 0);
    return r;
}
int[][] Edges(int n, int most, int lo = 1, int hi = 9, int first = 0) =>   // [u, v, weight], each pair at most once
    Enumerable.Range(0, Next(0, most)).Select(_ => new[] { Next(first, first + n - 1), Next(first, first + n - 1), Next(lo, hi) })
        .Where(e => e[0] != e[1]).DistinctBy(e => (Math.Min(e[0], e[1]), Math.Max(e[0], e[1]))).ToArray();
int[][] Clone(int[][] a) => a.Select(Copy).ToArray();
List<int>[] Adjacent(int n, int[][] edges, bool directed) {
    var adj = Enumerable.Range(0, n).Select(_ => new List<int>()).ToArray();
    foreach (var e in edges) { adj[e[0]].Add(e[1]); if (!directed) adj[e[1]].Add(e[0]); }
    return adj;
}
Dictionary<int, List<(int to, int w)>> Weighted(int n, int[][] edges, bool directed) {
    var adj = Enumerable.Range(0, n).ToDictionary(i => i, _ => new List<(int to, int w)>());
    foreach (var e in edges) { adj[e[0]].Add((e[1], e[2])); if (!directed) adj[e[1]].Add((e[0], e[2])); }
    return adj;
}
// Cheapest walk with at most `steps` edges, by trying all of them step by step
int[] Walks(int n, int[][] edges, int source, int steps) {
    var d = Enumerable.Repeat(Inf, n).ToArray();
    d[source] = 0;
    for (int s = 0; s < steps; s++) {
        var next = Copy(d);
        foreach (var e in edges) if (d[e[0]] != Inf) next[e[1]] = Math.Min(next[e[1]], d[e[0]] + e[2]);
        d = next;
    }
    return d;
}
int[][] BothWays(int[][] edges) => edges.Concat(edges.Select(e => new[] { e[1], e[0], e[2] })).ToArray();
bool[] Reachable(int n, int[][] edges, int from) => Walks(n, edges, from, n).Select(d => d != Inf).ToArray();
int Components(int n, int[][] edges) =>
    Enumerable.Range(0, n).Select(i => Array.IndexOf(Reachable(n, BothWays(edges), i), true)).Distinct().Count();
int CheapestTree(int n, int[][] edges) {                   // tries every set of n-1 edges
    var best = Subsets(Enumerable.Range(0, edges.Length).ToArray()).Where(s => s.Length == n - 1)
        .Select(s => s.Select(i => edges[i]).ToArray()).Where(s => Components(n, s) == 1)
        .Select(s => s.Sum(e => e[2])).ToArray();
    return best.Length == 0 ? -1 : best.Min();
}
bool IsTopological(IEnumerable<int> order, int n, int[][] edges) {
    var list = order.ToList();
    return list.Order().SequenceEqual(Enumerable.Range(0, n)) && edges.All(e => list.IndexOf(e[0]) < list.IndexOf(e[1]));
}
bool HasOrder(int n, int[][] edges) => Orders(Enumerable.Range(0, n).ToArray()).Any(o => IsTopological(o, n, edges));

// ---------- 00 Foundations ----------

Check("Search, sum, duplicates", () => {
    var a = Sorted(Ints(0, 8, 0, 9)); int t = Next(-1, 10);
    int i = C0002.I1.BinarySearch(a, t);
    Equal(i >= 0 && a[i] == t, a.Contains(t), a, t);
    Equal(C0002.I1.Sum(a), a.Sum());
    Equal(C0002.I1.HasDuplicateNaive(a), a.Distinct().Count() < a.Length, a);
    Equal(C0002.I1.HasDuplicateFast(a), a.Distinct().Count() < a.Length, a);
    var b = Sorted(Ints(0, 8, 0, 9));
    Equal(C0002.P3.Merge(a, b), a.Concat(b).Order(), a, b);
    bool pair = a.Where((x, p) => a.Where((y, q) => p != q && x + y == t).Any()).Any();
    Equal(C0002.P4.TwoSumExists(a, t), pair, a, t);
});
Check("Recursion", () => {
    int n = Next(0, 20); var a = Ints(0, 6, 1, 9).Distinct().ToArray(); string s = Letters(0, 6, "abc");
    Equal(C0003.I1.Factorial(n), Enumerable.Range(1, n).Aggregate(1L, (x, y) => x * y));
    Equal(C0003.I1.SumFrom(a, 0), a.Sum());
    Equal(C0003.I1.Reverse(s), new string(s.Reverse().ToArray()));
    long x0 = 0, x1 = 1; for (int i = 0; i < n; i++) (x0, x1) = (x1, x0 + x1);
    Equal(C0003.I1.Fib(n), x0, n);
    Equal(C0606.I1.Fib(n), x0, n); Equal(C0606.I1.FibTab(n), x0, n); Equal(C0606.I1.FibFast(n), x0, n);
    double b = Next(1, 5) / 2.0; int e = Next(-8, 8);
    if (e >= 0 && Math.Abs(C0003.P1.Power(b, e) / Math.Pow(b, e) - 1) > 1e-9) throw new Exception($"Power({b}, {e})");
    if (Math.Abs(C0603.P1.MyPow(b, e) / Math.Pow(b, e) - 1) > 1e-9) throw new Exception($"MyPow({b}, {e})");
    int big = Next(0, 1_000_000);
    Equal(C0003.P2.DigitSum(big), big.ToString().Sum(c => c - '0'), big);
    Equal(AsSet(C0003.P3.Subsets(a)), AsSet(Subsets(a)), a);
    Equal(AsSet(C0004.P4.Subsets(a)), AsSet(Subsets(a)), a);
    Equal(AsSet(C0604.P1.Subsets(a)), AsSet(Subsets(a)), a);
});
Once("Powers with extreme exponents", () => {
    Equal(C0603.P1.MyPow(1, int.MinValue), 1.0);
    Equal(C0603.P1.MyPow(2, int.MinValue), 0.0);
});
Check("Bits", () => {
    int x = random.Next(int.MinValue, int.MaxValue); int small = Next(-2, 70);
    Equal(C0004.I1.CountBits(x), System.Numerics.BitOperations.PopCount((uint)x), x);
    Equal(C0004.P2.HammingWeight((uint)x), System.Numerics.BitOperations.PopCount((uint)x), x);
    Equal(C0004.I1.IsPowerOfTwo(small), Enumerable.Range(0, 30).Any(i => 1 << i == small), small);
    var a = Ints(0, 5, -9, 9).Distinct().ToArray();
    var twice = a.Concat(a).Append(100).OrderBy(_ => random.Next()).ToArray();
    Equal(C0004.I1.SingleNumber(twice), 100, twice); Equal(C0004.P1.SingleNumber(twice), 100, twice);
    int n = Next(0, 40);
    Equal(C0004.P3.CountBitsUpTo(n), Enumerable.Range(0, n + 1).Select(i => Convert.ToString(i, 2).Count(c => c == '1')), n);
});

// ---------- 01 Linear structures ----------

Check("Arrays", () => {
    var a = Ints(2, 7, -9, 9); int i = random.Next(a.Length), j = (i + Next(1, a.Length - 1)) % a.Length;
    int target = a[i] + a[j];
    foreach (var pair in new[] { C0101.P1.TwoSum(a, target), C0106.P1.TwoSum(a, target), C0501.P3.TwoSum(a, target) })
        if (pair.Length != 2 || pair[0] == pair[1] || a[pair[0]] + a[pair[1]] != target) throw new Exception($"TwoSum {Text(a)} {target}");
    var s = Sorted(Ints(0, 8, 0, 4)); var s2 = Copy(s);
    int kept = C0101.P2.RemoveDuplicates(s2);
    Equal(s2[..kept], s.Distinct(), s);
    var r = Ints(0, 7, 0, 9); var r2 = Copy(r); int k = Next(0, 20);
    C0101.P3.Rotate(r2, k);
    Equal(r2, r.Select((_, x) => r[((x - k) % r.Length + r.Length) % r.Length]), r, k);
    Equal(C0101.P4.ProductExceptSelf(a), a.Select((_, x) => a.Where((_, y) => y != x).Aggregate(1, (p, q) => p * q)), a);
});
Check("Strings", () => {
    string s = Letters(0, 8, "aB, b"), t = Letters(0, 5), u = Letters(0, 5), v = Letters(0, 8, "abc");
    var clean = s.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray();
    Equal(C0102.P1.IsPalindrome(s), clean.SequenceEqual(clean.Reverse()), s);
    Equal(C0102.P2.IsAnagram(t, u), t.Order().SequenceEqual(u.Order()), t, u);
    int longest = Parts(v.Select(c => (int)c).ToArray()).Where(p => p.Distinct().Count() == p.Length).Select(p => p.Length).DefaultIfEmpty().Max();
    Equal(C0102.P3.LengthOfLongestSubstring(v), longest, v); Equal(C0601.P2.LengthOfLongestSubstring(v), longest, v);
    var words = Enumerable.Range(0, Next(0, 6)).Select(_ => Letters(1, 3)).ToArray();
    string Groups(IEnumerable<IEnumerable<string>> g) => string.Join("|", g.Select(x => string.Join(",", x.Order())).Order(StringComparer.Ordinal));
    Equal(Groups(C0102.P4.GroupAnagrams(words)), Groups(words.GroupBy(w => new string(w.Order().ToArray()))), words);
    Equal(C0106.P2.FirstUniqChar(v), v.ToList().FindIndex(c => v.Count(x => x == c) == 1), v);
});
Check("Linked lists", () => {
    var list = new C0103.I1.LinkedList<int>(); var model = new List<int>();
    for (int i = 0; i < 12; i++) {
        int x = Next(0, 4);
        switch (Next(0, 3)) {
            case 0: list.Prepend(x); model.Insert(0, x); break;
            case 1: list.Append(x); model.Add(x); break;
            case 2: Equal(list.Delete(x), model.Remove(x), model, x); break;
            default: list.Reverse(); model.Reverse(); break;
        }
    }
    // Empty the list from the front to see its order
    foreach (int x in model.ToList()) Equal(list.Delete(x), true, model);
    Equal(list.Delete(0), false);

    var a = Ints(0, 7, 0, 9);
    Equal(ChainValues(C0103.P1.Reverse(Chain(a))), a.Reverse(), a);
    if (a.Length > 0) Equal(ChainValues(C0103.P2.Middle(Chain(a))), a[(a.Length / 2)..], a);
    var p = Sorted(Ints(0, 6, 0, 9)); var q = Sorted(Ints(0, 6, 0, 9));
    Equal(ChainValues(C0103.P3.Merge(Chain(p), Chain(q))), p.Concat(q).Order(), p, q);

    var nodes = a.Select(x => new C0103.I1.Node<int>(x)).ToArray();
    for (int i = 0; i + 1 < nodes.Length; i++) nodes[i].Next = nodes[i + 1];
    var entry = nodes.Length > 0 && Next(0, 1) == 1 ? nodes[random.Next(nodes.Length)] : null;
    if (entry != null) nodes[^1].Next = entry;
    Equal(C0103.I2.HasCycle(nodes.FirstOrDefault()), entry != null);
    if (C0103.P4.DetectCycleStart(nodes.FirstOrDefault()) != entry) throw new Exception("wrong start of the cycle");
});
Check("Stacks and queues", () => {
    var stack = new C0104.I2.Stack<int>(); var min = new C0104.P2.MinStack(); var two = new C0105.P1.MyStack();
    var model = new Stack<int>();
    var queue = new C0105.I2.CircularQueue<int>(Next(0, 4)); var queueModel = new Queue<int>();
    for (int i = 0; i < 40; i++) {
        int x = Next(-3, 3);
        if (Next(0, 2) > 0 || model.Count == 0) { stack.Push(x); min.Push(x); two.Push(x); model.Push(x); }
        else { int top = model.Pop(); Equal(stack.Pop(), top); Equal(two.Pop(), top); min.Pop(); }
        Equal(stack.Count, model.Count); Equal(stack.IsEmpty, model.Count == 0); Equal(two.Empty(), model.Count == 0);
        if (model.Count > 0) {
            Equal(stack.Peek(), model.Peek()); Equal(min.Top(), model.Peek()); Equal(two.Top(), model.Peek());
            Equal(min.GetMin(), model.Min());
        }
        if (Next(0, 2) > 0 || queueModel.Count == 0) { queue.Enqueue(x); queueModel.Enqueue(x); }
        else Equal(queue.Dequeue(), queueModel.Dequeue());
        Equal(queue.Count, queueModel.Count);
    }
});
Check("Stack and queue exercises", () => {
    string s = Letters(0, 6, "()[]"), rest = s;
    while (rest.Contains("()") || rest.Contains("[]")) rest = rest.Replace("()", "").Replace("[]", "");
    Equal(C0104.P1.IsValid(s), rest == "", s);
    var t = Ints(0, 8, 0, 5);
    Equal(C0104.P4.DailyTemperatures(t), t.Select((x, i) => Math.Max(0, Array.FindIndex(t, i, y => y > x) - i)), t);
    var a = Ints(1, 8, -5, 5); int k = Next(1, a.Length);
    Equal(C0105.P4.MaxSlidingWindow(a, k), Enumerable.Range(0, a.Length - k + 1).Select(i => a[i..(i + k)].Max()), a, k);
    var counter = new C0105.P2.RecentCounter(); var pings = new List<int>(); int time = 0;
    for (int i = 0; i < 20; i++) { time += Next(1, 1500); pings.Add(time); Equal(counter.Ping(time), pings.Count(p => p >= time - 3000), pings); }
    var tree = RandomTree(Next(0, 8));
    Equal(C0105.P3.LevelOrder(tree), Levels(tree));
});
Once("Reverse Polish notation", () => {
    Equal(C0104.P3.EvalRPN(["2", "1", "+", "3", "*"]), 9);
    Equal(C0104.P3.EvalRPN(["4", "13", "5", "/", "+"]), 6);
    Equal(C0104.P3.EvalRPN(["7", "-2", "/", "1", "-"]), -4);
});
Check("Hash tables", () => {
    var map = new C0106.I2.HashMap<int, int>(); var model = new Dictionary<int, int>();
    for (int i = 0; i < 60; i++) {
        int key = Next(-40, 40);
        if (Next(0, 1) == 0) { map.Put(key, i); model[key] = i; }
        bool found = map.TryGet(key, out int v), expected = model.TryGetValue(key, out int w);
        Equal(found, expected, key); if (found) Equal(v, w, key);
    }
    var a = Ints(0, 8, -3, 3); int k = Next(-4, 4);
    Equal(C0106.P3.SubarraySum(a, k), Parts(a).Count(p => p.Sum() == k), a, k);
    Equal(C0602.P2.SubarraySum(a, k), Parts(a).Count(p => p.Sum() == k), a, k);

    int capacity = Next(1, 4); var cache = new C0106.P4.LRUCache(capacity); var recent = new List<(int key, int value)>();
    for (int i = 0; i < 40; i++) {
        int key = Next(0, 6), at = recent.FindIndex(p => p.key == key);
        if (Next(0, 1) == 0) {
            Equal(cache.Get(key), at < 0 ? -1 : recent[at].value);
            if (at >= 0) { var p = recent[at]; recent.RemoveAt(at); recent.Add(p); }
        } else {
            cache.Put(key, i);
            if (at >= 0) recent.RemoveAt(at); else if (recent.Count == capacity) recent.RemoveAt(0);
            recent.Add((key, i));
        }
    }
});
Check(".NET collections", () => {
    var a = Ints(0, 6, 0, 5); var b = Ints(0, 6, 0, 5);
    Equal(C0107.P1.Intersection(a, b).Order(), a.Intersect(b).Order(), a, b);
    var calendar = new C0107.P2.MyCalendar(); var booked = new List<(int s, int e)>();
    for (int i = 0; i < 15; i++) {
        int s = Next(0, 30), e = s + Next(1, 5); bool free = booked.All(x => e <= x.s || s >= x.e);
        Equal(calendar.Book(s, e), free, booked, s, e);
        if (free) booked.Add((s, e));
    }
    var set = new C0107.P3.RandomizedSet(); var model = new HashSet<int>();
    for (int i = 0; i < 30; i++) {
        int x = Next(0, 6);
        if (Next(0, 1) == 0) Equal(set.Insert(x), model.Add(x)); else Equal(set.Remove(x), model.Remove(x));
        if (model.Count > 0) Equal(model.Contains(set.GetRandom()), true);
    }
});

// ---------- 02 Trees and heaps ----------

Check("Binary search tree", () => {
    var bst = new Tree.BST(); var model = new SortedSet<int>();
    for (int i = 0; i < 25; i++) {
        int x = Next(0, 12);
        if (Next(0, 2) > 0) { bst.Insert(x); model.Add(x); } else { bst.Delete(x); model.Remove(x); }
        var order = new List<int>();
        void Go(Tree.TreeNode n) { if (n != null) { Go(n.Left); order.Add(n.Val); Go(n.Right); } }
        Go(bst.Root);
        Equal(order, model); Equal(bst.Contains(x), model.Contains(x));
    }
    if (model.Count == 0) return;
    int k = Next(1, model.Count);
    Equal(C0201.P4.KthSmallest(bst.Root, k), model.ElementAt(k - 1), model, k);
    Equal(C0201.P2.IsValidBST(bst.Root), true);
    var all = new List<Tree.TreeNode>();
    void Collect(Tree.TreeNode n) { if (n != null) { all.Add(n); Collect(n.Left); Collect(n.Right); } }
    Collect(bst.Root);
    bool Under(Tree.TreeNode n, Tree.TreeNode x) => n != null && (n == x || Under(n.Left, x) || Under(n.Right, x));
    var p = all[random.Next(all.Count)]; var q = all[random.Next(all.Count)];
    // the lowest node that has both below it (or is one of them)
    Equal(C0201.P3.LCA(bst.Root, p, q).Val, all.Last(n => Under(n, p) && Under(n, q)).Val, p.Val, q.Val);
    var changed = all[random.Next(all.Count)]; changed.Val = Next(0, 12);
    var values = new List<int>(); void Read(Tree.TreeNode n) { if (n != null) { Read(n.Left); values.Add(n.Val); Read(n.Right); } }
    Read(bst.Root);
    Equal(C0201.P2.IsValidBST(bst.Root), values.Zip(values.Skip(1)).All(x => x.First < x.Second), values);
});
Check("Traversals", () => {
    var tree = RandomTree(Next(0, 8)); var expected = InOrderOf(tree);
    var pre = new List<int>(); C0202.I1.PreOrder(tree, pre);
    var post = new List<int>(); C0202.I1.PostOrder(tree, post);
    var inside = new List<int>(); C0202.I1.InOrder(tree, inside);
    IEnumerable<int> Pre(TreeNode n) => n == null ? [] : [n.Val, .. Pre(n.Left), .. Pre(n.Right)];
    IEnumerable<int> Post(TreeNode n) => n == null ? [] : [.. Post(n.Left), .. Post(n.Right), n.Val];
    Equal(pre, Pre(tree)); Equal(post, Post(tree)); Equal(inside, expected);
    Equal(C0202.I1.InOrderIterative(tree), expected); Equal(C0202.P1.InorderTraversal(tree), expected);
    Equal(C0202.I1.LevelOrder(tree), Levels(tree)); Equal(C0202.P4.RightSideView(tree), Levels(tree).Select(l => l[^1]));
    Equal(C0202.P2.MaxDepth(tree), Depth(tree));
    bool Balanced(TreeNode n) => n == null || Math.Abs(Depth(n.Left) - Depth(n.Right)) < 2 && Balanced(n.Left) && Balanced(n.Right);
    Equal(C0203.P1.IsBalanced(tree), Balanced(tree));
    var a = Sorted(Ints(0, 9, 0, 50)).Distinct().ToArray(); var built = C0203.P2.SortedArrayToBST(a);
    Equal(InOrderOf(built), a); Equal(Balanced(built), true, a);
});
Check("AVL tree", () => {
    var tree = new C0203.I1.AvlTree(); var model = new SortedSet<int>();
    for (int i = 0; i < 60; i++) {
        int x = Next(0, 40);
        if (Next(0, 2) > 0) { tree.Insert(x); model.Add(x); } else { tree.Delete(x); model.Remove(x); }
        // an AVL tree with n nodes is at most about 1.44 · log2(n + 2) high
        if (tree.Height > 1.4405 * Math.Log2(model.Count + 2)) throw new Exception($"height {tree.Height} for {model.Count} keys");
    }
});
Once("AVL height for 1 to 7", () => {
    var tree = new C0203.I1.AvlTree(); for (int i = 1; i <= 7; i++) tree.Insert(i);
    Equal(tree.Height, 3);
});
Check("Heaps", () => {
    var heap = new C0204.I2.MinHeap(); var model = new List<int>(); var median = new C0204.P4.MedianFinder(); var seen = new List<int>();
    for (int i = 0; i < 30; i++) {
        if (Next(0, 2) > 0 || model.Count == 0) { int x = Next(-9, 9); heap.Push(x); model.Add(x); }
        else { Equal(heap.Peek(), model.Min()); Equal(heap.Pop(), model.Min()); model.Remove(model.Min()); }
        Equal(heap.Count, model.Count);
        int y = Next(-9, 9); median.AddNum(y); seen.Add(y); seen.Sort();
        Equal(median.FindMedian(), (seen[(seen.Count - 1) / 2] + seen[seen.Count / 2]) / 2.0, seen);
    }
    var a = Ints(1, 8, -9, 9); int k = Next(1, a.Length); int kth = a.OrderDescending().ElementAt(k - 1);
    Equal(C0204.P1.FindKthLargest(Copy(a), k), kth, a, k); Equal(C0406.P2.FindKthLargest(Copy(a), k), kth, a, k);
    Equal(C0405.P2.FindKthLargest(Copy(a), k), kth, a, k); Equal(C0402.P2.KthSmallest(Copy(a), k), a.Order().ElementAt(k - 1), a, k);
    var stones = Ints(1, 7, 1, 9); var left = stones.ToList();
    while (left.Count > 1) { left.Sort(); int d = left[^1] - left[^2]; left.RemoveRange(left.Count - 2, 2); if (d > 0) left.Add(d); }
    Equal(C0204.P2.LastStoneWeight(stones), left.FirstOrDefault(), stones);
    var lists = Enumerable.Range(0, Next(0, 4)).Select(_ => Sorted(Ints(0, 4, 0, 9))).ToArray();
    Equal(Values(C0204.P3.MergeKLists(lists.Select(List).ToArray())), lists.SelectMany(x => x).Order(), lists);
    Equal(Values(C0603.P3.MergeKLists(lists.Select(List).ToArray())), lists.SelectMany(x => x).Order(), lists);
});
Once("Largest first, with extreme values", () => {
    int[] a = [int.MinValue, int.MaxValue, 0, -1];
    Equal(C0204.P1.FindKthLargest(Copy(a), 1), int.MaxValue); Equal(C0406.P2.FindKthLargest(Copy(a), 4), int.MinValue);
    var median = new C0204.P4.MedianFinder(); median.AddNum(int.MaxValue); median.AddNum(int.MaxValue);
    Equal(median.FindMedian(), (double)int.MaxValue);
    median = new C0204.P4.MedianFinder(); foreach (int x in new[] { int.MinValue, int.MaxValue, 5, int.MinValue, 7 }) median.AddNum(x);
    Equal(median.FindMedian(), 5.0);
});
Check("Tries", () => {
    var trie = new C0205.I1.Trie(); var dictionary = new C0205.P2.WordDictionary(); var words = new HashSet<string>();
    for (int i = 0; i < 8; i++) { string w = Letters(1, 4); trie.Insert(w); dictionary.AddWord(w); words.Add(w); }
    string q = Letters(1, 4), pattern = Letters(1, 4, "ab.");
    Equal(trie.Search(q), words.Contains(q), words, q); Equal(trie.StartsWith(q), words.Any(w => w.StartsWith(q, StringComparison.Ordinal)), words, q);
    Equal(trie.WordsWithPrefix(q).Order(StringComparer.Ordinal), words.Where(w => w.StartsWith(q, StringComparison.Ordinal)).Order(StringComparer.Ordinal), words, q);
    Equal(dictionary.Search(pattern), words.Any(w => w.Length == pattern.Length && w.Zip(pattern).All(x => x.Second == '.' || x.First == x.Second)), words, pattern);
    var some = Enumerable.Range(0, Next(1, 4)).Select(_ => Letters(0, 5)).ToArray();
    int common = 0; while (some.All(w => w.Length > common && w[common] == some[0][common])) common++;
    Equal(C0205.P3.LongestCommonPrefix(some), some[0][..common], some);

    var board = CharGrid("ab"); int rows = board.Length, cols = board[0].Length;
    bool OnBoard(string w) {
        bool Go(int r, int c, int i, HashSet<(int, int)> used) =>
            board[r][c] == w[i] && (i == w.Length - 1 || Around(r, c, rows, cols).Any(p => !used.Contains(p) && Go(p.r, p.c, i + 1, [.. used, p])));
        return Enumerable.Range(0, rows).Any(r => Enumerable.Range(0, cols).Any(c => Go(r, c, 0, [(r, c)])));
    }
    Equal(C0205.P4.FindWords(board, words.ToArray()).Order(StringComparer.Ordinal), words.Where(OnBoard).Order(StringComparer.Ordinal), board, words);
    Equal(C0604.P4.Exist(board, q), OnBoard(q), board, q);
});
Check("Union-find", () => {
    int n = Next(1, 6); var edges = Edges(n, 7); var uf = new C0206.I1.UnionFind(n);
    foreach (var e in edges) uf.Union(e[0], e[1]);
    Equal(uf.Count, Components(n, edges), n, edges); Equal(C0206.P1.CountComponents(n, edges), Components(n, edges), n, edges);
    int a = random.Next(n), b = random.Next(n);
    Equal(uf.Connected(a, b), Reachable(n, BothWays(edges), a)[b], n, edges, a, b);
    // a tree on 1..m plus one edge: the answer is the last edge whose removal leaves everything connected
    int m = Next(3, 6); var tree = Enumerable.Range(2, m - 1).Select(v => new[] { Next(1, v - 1), v, 1 }).ToList();
    int[] extra; do extra = [Next(1, m), Next(1, m), 1]; while (extra[0] >= extra[1] || tree.Any(t => t[0] == extra[0] && t[1] == extra[1]));
    tree.Insert(Next(0, tree.Count), extra); var all = tree.ToArray();
    int[][] Without(int i) => all.Where((_, j) => j != i).Select(t => new[] { t[0] - 1, t[1] - 1, 1 }).ToArray();
    int last = Enumerable.Range(0, all.Length).Last(i => Components(m, Without(i)) == 1);
    Equal(C0206.P2.FindRedundantConnection(all.Select(t => t[..2]).ToArray()), all[last][..2], all.Select(t => t[..2]));
});
Once("Merge accounts", () => {
    var merged = C0206.P4.AccountsMerge([["Ann", "a@x", "b@x"], ["Bob", "c@x"], ["Ann", "d@x", "b@x"], ["Ann", "e@x"]]);
    Equal(merged.Select(m => string.Join(" ", m)).Order(StringComparer.Ordinal), new[] { "Ann a@x b@x d@x", "Ann e@x", "Bob c@x" });
});
Check("Fenwick and segment trees", () => {
    var a = Ints(1, 8, -9, 9); int n = a.Length;
    var fenwick = new C0207.I1.Fenwick(n); for (int i = 0; i < n; i++) fenwick.Update(i + 1, a[i]);   // counts from 1
    var segment = new C0207.I2.SegmentTree(a); var sums = new C0207.P1.NumArray(Copy(a)); var min = new C0207.P3.MinSegmentTree(a);
    for (int step = 0; step < 10; step++) {
        int l = random.Next(n), r = Next(l, n - 1), at = random.Next(n), value = Next(-9, 9);
        long expected = a[l..(r + 1)].Sum();
        Equal(fenwick.RangeSum(l + 1, r + 1), expected, a, l, r); Equal(segment.Query(l, r), expected, a, l, r);
        Equal(sums.SumRange(l, r), expected, a, l, r); Equal(min.Min(l, r), a[l..(r + 1)].Min(), a, l, r);
        fenwick.Update(at + 1, value - a[at]); segment.Update(at, value); sums.Update(at, value); min.Update(at, value);
        a[at] = value;
    }
    Equal(C0207.P2.CountSmaller(a), a.Select((x, i) => a[i..].Count(y => y < x)), a);
});
Check("B-tree", () => {
    var tree = new C0208.I1.BTree(Next(2, 4)); var model = new SortedSet<int>();
    for (int i = 0; i < 80; i++) { int x = Next(0, 100); Equal(tree.Add(x), model.Add(x), x); }
    int from = Next(-5, 105), to = Next(from, 110), q = Next(-5, 105);
    Equal(tree.Range(from, to), model.Where(x => x >= from && x <= to), from, to); Equal(tree.Contains(q), model.Contains(q), q);
    Equal(C0208.P2.CountRange(tree, from, to), model.Count(x => x >= from && x <= to));
    if (tree.Levels > 7) throw new Exception($"{tree.Levels} levels");
    int cols = Next(1, 4), rows = Next(1, 4); var values = Sorted(Ints(rows * cols, rows * cols, 0, 20));
    Equal(C0208.P3.SearchMatrix(values.Chunk(cols).ToArray(), q), values.Contains(q), values, cols, q);
});
Once("B-tree levels", () => { Equal(C0208.P1.LevelsNeeded(50_000_000, 400), 3); Equal(C0208.P1.LevelsNeeded(400, 400), 1); });

// ---------- 03 Graphs ----------

Check("Representations", () => {
    int n = Next(1, 5); var edges = Edges(n, 8, first: 1);
    var adj = C0301.P1.BuildGraph(n + 1, edges);
    Equal(adj.Select(x => x.Order()), Adjacent(n + 1, edges, false).Select(x => x.Order()), edges);
    int judge = Enumerable.Range(1, n).FirstOrDefault(j => edges.All(e => e[0] != j) && edges.Count(e => e[1] == j) == n - 1, -1);
    Equal(C0301.P2.FindJudge(n, edges), judge, n, edges);
    int from = Next(1, n), to = Next(1, n);
    Equal(C0301.P3.ValidPath(n + 1, edges, from, to), Reachable(n + 1, BothWays(edges), from)[to], edges, from, to);
    var graph = new C0301.I1.Graph(directed: true); foreach (var e in edges) graph.AddEdge(e[0], e[1]);
    foreach (int v in graph.Vertices) Equal(graph.Neighbors(v), edges.Where(e => e[0] == v).Select(e => e[1]), edges, v);
});
Check("BFS and DFS", () => {
    int n = Next(1, 6), s = random.Next(n); var edges = Edges(n, 8, 1, 1); var adj = Adjacent(n, edges, false);
    var dist = Walks(n, BothWays(edges), s, n); var reach = Enumerable.Range(0, n).Where(i => dist[i] != Inf).ToArray();
    Equal(C0302.I1.BfsDistances(adj, s), dist.Select(d => d == Inf ? -1 : d), edges, s);
    var bfs = C0302.I1.Bfs(adj, s);
    Equal(bfs.Order(), reach, edges, s); Equal(bfs.Select(v => dist[v]), bfs.Select(v => dist[v]).Order(), edges, s);
    var dfs = new List<int>(); C0302.I1.Dfs(adj, s, new bool[n], dfs);
    Equal(dfs.Order(), reach, edges, s); Equal(C0302.I1.DfsIterative(adj, s).Order(), reach, edges, s);
    Equal(C0302.I1.CountComponents(adj), Components(n, edges), n, edges);
});
Check("Grids", () => {
    var g = CharGrid("01"); int rows = g.Length, cols = g[0].Length; int Id(int r, int c) => r * cols + c;
    var cells = (from r in Enumerable.Range(0, rows) from c in Enumerable.Range(0, cols) select (r, c)).ToArray();
    var land = cells.Where(p => g[p.r][p.c] == '1').ToArray();
    var edges = land.SelectMany(p => Around(p.r, p.c, rows, cols).Where(q => g[q.r][q.c] == '1').Select(q => new[] { Id(p.r, p.c), Id(q.r, q.c), 1 })).ToArray();
    int islands = Components(rows * cols, edges) - (rows * cols - land.Length);
    char[][] Fresh() => g.Select(r => (char[])r.Clone()).ToArray();
    Equal(C0302.P1.NumIslands(Fresh()), islands, g); Equal(C0206.P3.NumIslands(Fresh()), islands, g);

    var o = Grid(0, 2); rows = o.Length; cols = o[0].Length; var old = Clone(o); int minutes = 0;
    while (true) {                                           // simulate minute by minute
        var turning = (from r in Enumerable.Range(0, rows) from c in Enumerable.Range(0, cols)
                       where o[r][c] == 1 && Around(r, c, rows, cols).Any(p => o[p.r][p.c] == 2) select (r, c)).ToArray();
        if (turning.Length == 0) break;
        foreach (var (r, c) in turning) o[r][c] = 2;
        minutes++;
    }
    Equal(C0302.P4.OrangesRotting(Clone(old)), o.Any(r => r.Contains(1)) ? -1 : minutes, old);

    int size = Next(1, 4); var m = Enumerable.Range(0, size).Select(_ => Enumerable.Range(0, size).Select(_ => Next(0, 2) / 2).ToArray()).ToArray();
    var steps = (from r in Enumerable.Range(0, size) from c in Enumerable.Range(0, size) from dr in new[] { -1, 0, 1 } from dc in new[] { -1, 0, 1 }
                 let x = r + dr let y = c + dc
                 where x >= 0 && y >= 0 && x < size && y < size && m[r][c] == 0 && m[x][y] == 0 select new[] { r * size + c, x * size + y, 1 }).ToArray();
    int far = m[0][0] == 1 || m[^1][^1] == 1 ? Inf : Walks(size * size, steps, 0, size * size)[^1];
    Equal(C0302.P2.ShortestPathBinaryMatrix(Clone(m)), far == Inf ? -1 : far + 1, m);

    var w = Grid(0, 1); rows = w.Length; cols = w[0].Length;
    var moves = (from r in Enumerable.Range(0, rows) from c in Enumerable.Range(0, cols) from p in Around(r, c, rows, cols)
                 select (cell: Id(r, c), to: p)).ToArray();
    var cost = moves.Select(e => new[] { e.cell, Id(e.to.r, e.to.c), w[e.to.r][e.to.c] }).ToArray();
    Equal(C0306.P2.MinimumObstacles(Clone(w)), w[0][0] + Walks(rows * cols, cost, 0, rows * cols)[^1], w);
    (int r, int c) start = (random.Next(rows), random.Next(cols)), goal = (random.Next(rows), random.Next(cols));
    if (w[start.r][start.c] == 1) return;
    var open = cost.Where(e => e[2] == 0).Select(e => new[] { e[0], e[1], 1 }).ToArray();
    int length = Walks(rows * cols, open, Id(start.r, start.c), rows * cols)[Id(goal.r, goal.c)];
    Equal(C0306.I1.AStar(w, start, goal), length == Inf ? -1 : length, w, start, goal);
});
Once("Clone a graph", () => {
    var a = new Node(1); var b = new Node(2); var c = new Node(3);
    a.neighbors.AddRange([b, c]); b.neighbors.AddRange([a, c]); c.neighbors.AddRange([a, b]);
    var copy = C0302.P3.CloneGraph(a);
    Equal(copy != a && copy.neighbors[0] != b, true);
    Equal(copy.neighbors.Select(x => x.val), new[] { 2, 3 }); Equal(copy.neighbors[0].neighbors[0] == copy, true);
    Equal(C0302.P3.CloneGraph(null) == null, true);
});
Check("Topological sort", () => {
    int n = Next(1, 5); var edges = Edges(n, 6); bool possible = HasOrder(n, edges);
    var kahn = C0303.I1.TopoSort(n, Clone(edges));
    if (possible ? !IsTopological(kahn, n, edges) : kahn is { Count: > 0 }) throw new Exception($"Kahn {Text(edges)} {Text(kahn)}");
    var dfs = C0303.I2.TopoSortDfs(n, Adjacent(n, edges, true));
    if (possible ? !IsTopological(dfs, n, edges) : dfs is { Count: > 0 }) throw new Exception($"DFS {Text(edges)} {Text(dfs)}");
    var needs = edges.Select(e => new[] { e[1], e[0] }).ToArray();        // [course, needed before it]
    Equal(C0303.P1.CanFinish(n, needs), possible, n, needs);
    var order = C0303.P2.FindOrder(n, needs);
    if (possible ? !IsTopological(order, n, edges) : order.Length > 0) throw new Exception($"FindOrder {Text(needs)}");
});
Check("Alien dictionary", () => {
    var words = Enumerable.Range(0, Next(1, 4)).Select(_ => Letters(1, 3, "abc")).ToArray();
    var letters = string.Concat(words).Distinct().Select(c => (int)c).ToArray();
    bool Fits(string alphabet) {
        for (int i = 1; i < words.Length; i++) {
            string p = words[i - 1], q = words[i]; int k = 0;
            while (k < p.Length && k < q.Length && p[k] == q[k]) k++;
            if (k == q.Length ? p.Length > q.Length : k < p.Length && alphabet.IndexOf(p[k]) > alphabet.IndexOf(q[k])) return false;
        }
        return true;
    }
    bool possible = Orders(letters).Any(o => Fits(string.Concat(o.Select(c => (char)c))));
    string answer = C0303.P3.AlienOrder(words);
    if (possible ? !(answer.Order().SequenceEqual(letters.Select(c => (char)c).Order()) && Fits(answer)) : answer != "")
        throw new Exception($"{Text(words)} gave {answer}");
});
Check("Shortest paths", () => {
    int n = Next(1, 6), s = random.Next(n); var edges = Edges(n, 10); var expected = Walks(n, edges, s, n);
    Equal(C0304.I1.Dijkstra(n, Weighted(n, edges, true), s), expected, n, edges, s);
    Equal(C0304.P1.NetworkDelayTime(edges.Select(e => new[] { e[0] + 1, e[1] + 1, e[2] }).ToArray(), n, s + 1),
        expected.Contains(Inf) ? -1 : expected.Max(), n, edges, s);
    int stops = Next(0, 3), dst = random.Next(n), price = Walks(n, edges, s, stops + 1)[dst];
    Equal(C0304.P2.FindCheapestPrice(n, edges, s, dst, stops), price == Inf ? -1 : price, n, edges, s, dst, stops);
    int limit = Next(1, 15);
    var reach = Enumerable.Range(0, n).Select(i => Walks(n, BothWays(edges), i, n).Count(d => d <= limit)).ToArray();
    Equal(C0304.P3.FindTheCity(n, edges, limit), Array.LastIndexOf(reach, reach.Min()), n, edges, limit);

    var signed = Edges(n, 10, -3, 9); var walk = Walks(n, signed, s, n - 1);
    bool negative = !walk.SequenceEqual(Walks(n, signed, s, 2 * n));
    Equal(C0304.I2.BellmanFord(n, signed, s), negative ? null : walk, n, signed, s);
    var all = new int[n, n];
    for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) all[i, j] = i == j ? 0 : Inf;
    foreach (var e in signed) all[e[0], e[1]] = e[2];
    C0304.I3.FloydWarshall(all, n);
    bool anyNegative = Enumerable.Range(0, n).Any(i => !Walks(n, signed, i, n - 1).SequenceEqual(Walks(n, signed, i, 2 * n)));
    Equal(Enumerable.Range(0, n).Any(i => all[i, i] < 0), anyNegative, n, signed);
    if (!anyNegative) Equal(Enumerable.Range(0, n).Select(j => all[s, j]), walk, n, signed, s);
}, 2000);
Check("Minimum spanning trees", () => {
    int n = Next(1, 5); var edges = Edges(n, 8); int expected = CheapestTree(n, edges);
    Equal(C0305.I1.KruskalMST(n, Clone(edges)), expected, n, edges); Equal(C0305.I2.PrimMST(n, Weighted(n, edges, false)), expected, n, edges);
    var from1 = edges.Select(e => new[] { e[0] + 1, e[1] + 1, e[2] }).ToArray();
    Equal(C0305.P2.MinimumCost(n, Clone(from1)), expected, n, edges);
    var points = Enumerable.Range(0, Next(1, 4)).Select(_ => new[] { Next(0, 9), Next(0, 9) }).ToArray(); int m = points.Length;
    var full = (from i in Enumerable.Range(0, m) from j in Enumerable.Range(0, i)
                select new[] { i, j, Math.Abs(points[i][0] - points[j][0]) + Math.Abs(points[i][1] - points[j][1]) }).ToArray();
    Equal(C0305.P1.MinCostConnectPoints(points), CheapestTree(m, full), points);
    // water: choose the houses with a well, then the cheapest pipes; every part needs a well
    int h = Next(1, 3); var pipes = Edges(h, 4, first: 1); var wells = Ints(h, h, 1, 9);
    int best = (from w in Subsets(Enumerable.Range(1, h).ToArray()) from p in Subsets(Enumerable.Range(0, pipes.Length).ToArray())
                let used = BothWays(p.Select(i => pipes[i]).ToArray())
                where Enumerable.Range(1, h).All(x => w.Any(y => Reachable(h + 1, used, y)[x]))
                select w.Sum(x => wells[x - 1]) + p.Sum(i => pipes[i][2])).Min();
    Equal(C0305.P3.MinCostToSupplyWater(h, wells, pipes), best, h, wells, pipes);
}, 200);
Check("More graph algorithms", () => {
    int n = Next(1, 5); var edges = Edges(n, 7); var adj = Adjacent(n, edges, false);
    bool bipartite = Enumerable.Range(0, 1 << n).Any(mask => edges.All(e => (mask >> e[0] & 1) != (mask >> e[1] & 1)));
    var color = C0306.I1.TwoColor(adj);
    Equal(color != null, bipartite, n, edges); if (color != null) Equal(edges.All(e => color[e[0]] != color[e[1]]), true, n, edges);
    Equal(C0306.P1.PossibleBipartition(n, edges.Select(e => new[] { e[0] + 1, e[1] + 1 }).ToArray()), bipartite, n, edges);

    var oneWay = Enumerable.Range(0, Next(0, 9)).Select(_ => new[] { random.Next(n), random.Next(n), Next(0, 1) }).ToArray();
    var directed = Adjacent(n, oneWay, true); var comp = C0306.I1.StronglyConnected(directed);
    var reach = Enumerable.Range(0, n).Select(i => Reachable(n, oneWay, i)).ToArray();
    for (int a = 0; a < n; a++) for (int b = 0; b < n; b++) Equal(comp[a] == comp[b], reach[a][b] && reach[b][a], n, oneWay, a, b);
    int fewest = Subsets(Enumerable.Range(0, n).ToArray()).Where(s => Enumerable.Range(0, n).All(v => s.Any(u => reach[u][v]))).Min(s => s.Length);
    Equal(C0306.P3.FewestStarts(directed), fewest, n, oneWay);
    int source = random.Next(n);
    Equal(C0306.I1.ZeroOneBfs(Weighted(n, oneWay, true).OrderBy(p => p.Key).Select(p => p.Value).ToArray(), source), Walks(n, oneWay, source, n), n, oneWay, source);
});

// ---------- 04 Sorting ----------

void CheckSort(string name, Action<int[]> sort, int lo, int hi, params int[][] extra) => Check(name, () => {
    foreach (var a in extra.Append(Ints(0, 12, lo, hi)).Append(Ints(0, 60, lo / 10, hi / 10))) {
        var b = Copy(a); sort(b);
        Equal(b, a.Order(), a); Equal(C0803.P2.IsSortOf(a, b), true, a);
    }
}, 200);
int[][] extremes = [[int.MaxValue, 0, int.MinValue, -1, int.MaxValue]];
CheckSort("BubbleSort", C0401.I1.BubbleSort, -50, 50, extremes);
CheckSort("SelectionSort", C0402.I1.SelectionSort, -50, 50, extremes);
CheckSort("InsertionSort", C0403.I1.InsertionSort, -50, 50, extremes);
CheckSort("MergeSort", C0404.I1.MergeSort, -50, 50, extremes);
CheckSort("QuickSort", C0405.I1.QuickSort, -50, 50, extremes);
CheckSort("QuickSort3", C0405.I2.QuickSort3, -50, 50, extremes);
CheckSort("HeapSort", C0406.I1.HeapSort, -50, 50, extremes);
CheckSort("CountingSort", a => C0407.I1.CountingSort(Copy(a)).CopyTo(a, 0), -50, 50);
CheckSort("RadixSort", C0408.I1.RadixSort, 0, 5000, [int.MaxValue, 0, 1_999_999_999, 7]);
CheckSort("RadixSortAny", C0408.I2.RadixSortAny, -5000, 5000, extremes);
CheckSort("BucketSortInts", C0409.P3.BucketSortInts, -50, 50, extremes);
Check("Sorting exercises", () => {
    var a = Ints(0, 7, 0, 6); var d = a.Select(x => x / 7.0).ToArray(); var e = (double[])d.Clone();
    C0409.I1.BucketSort(e); Equal(e, d.Order(), d);
    long inversions = a.Select((x, i) => a[i..].Count(y => y < x)).Sum();
    Equal(C0401.P1.BubbleSortCountSwaps(Copy(a)), inversions, a); Equal(C0404.P3.CountInversions(Copy(a)), inversions, a);
    Equal(C0401.P2.OnePassSorted(Copy(a)), a.SequenceEqual(a.Order()), a);
    Equal(Values(C0403.P1.InsertionSortList(List(a))), a.Order(), a);
    var near = Sorted(a); for (int i = 0; i + 1 < near.Length; i += 2) (near[i], near[i + 1]) = (near[i + 1], near[i]);
    C0403.P2.SortKSorted(near); Equal(near, a.Order());
    var b = Sorted(Ints(0, 6, 0, 9)); Equal(C0404.P2.MergeSorted(Sorted(a), b), a.Concat(b).Order(), a, b);
    var colors = Ints(0, 8, 0, 2); var c2 = Copy(colors); C0405.P3.SortColors(c2); Equal(c2, colors.Order(), colors);
    int gap = a.Length < 2 ? 0 : a.Order().Zip(a.Order().Skip(1), (x, y) => y - x).Max();
    Equal(C0408.P2.MaximumGap(Copy(a)), gap, a); Equal(C0409.P2.MaximumGap(Copy(a)), gap, a);
    var points = Enumerable.Range(0, Next(1, 6)).Select(_ => new[] { Next(-5, 5), Next(-5, 5) }).ToArray(); int k = Next(1, points.Length);
    int Far(int[] p) => p[0] * p[0] + p[1] * p[1];
    Equal(C0406.P3.KClosest(Clone(points), k).Select(Far).Order(), points.Select(Far).Order().Take(k), points, k);
    string s = Letters(0, 8, "abcA"), f = C0407.P2.FrequencySort(s);
    Equal(f.Order(), s.Order(), s); var runs = f.Select(c => s.Count(x => x == c)).ToArray();
    Equal(runs, runs.OrderDescending(), s); Equal(f.Where((c, i) => i == 0 || f[i - 1] != c).Count(), s.Distinct().Count(), s);
    var words = Enumerable.Range(0, Next(0, 7)).Select(_ => Letters(3, 3, "abcz")).ToArray(); var sorted = (string[])words.Clone();
    C0408.P3.SortFixedLength(sorted, 3); Equal(sorted, words.Order(StringComparer.Ordinal), words);
    var distinct = a.Distinct().ToArray(); int cycles = 0; var target = Sorted(distinct); var visited = new bool[distinct.Length];
    for (int i = 0; i < distinct.Length; i++) { if (visited[i]) continue; cycles++; for (int j = i; !visited[j]; j = Array.IndexOf(target, distinct[j])) visited[j] = true; }
    Equal(C0402.P1.SelectionSortSwaps(Copy(distinct)), distinct.Length - cycles, distinct);
});

// ---------- 05 Searching ----------

Check("Searching", () => {
    var a = Sorted(Ints(0, 9, 0, 9)); int t = Next(-1, 10);
    foreach (var search in new Func<int[], int, int>[] { C0501.I1.LinearSearch, C0502.I1.BinarySearch, C0503.I1.JumpSearch, C0504.I1.ExponentialSearch }) {
        int i = search(a, t); Equal(i >= 0 ? a[i] : -99, a.Contains(t) ? t : -99, search.Method.Name, a, t);
    }
    int lower = a.Count(x => x < t), upper = a.Count(x => x <= t);
    Equal(C0502.I2.LowerBound(a, t), lower, a, t); Equal(C0502.P2.SearchInsert(a.Distinct().ToArray(), t), a.Distinct().Count(x => x < t), a, t);
    Equal(C0502.P3.SearchRange(a, t), lower == upper ? new[] { -1, -1 } : new[] { lower, upper - 1 }, a, t);
    Equal(C0503.P2.FirstAtLeast(a, t), lower == a.Length ? -1 : lower, a, t);
    int found = C0504.P1.SearchUnbounded(i => i < a.Length ? a[i] : int.MaxValue, t);
    Equal(found >= 0 ? a[found] : -99, a.Contains(t) ? t : -99, a, t);
    int threshold = Next(0, 20); Equal(C0502.I3.BinarySearchAnswer(0, 20, x => x >= threshold), threshold);
    var piles = Ints(1, 5, 1, 12); int hours = Next(piles.Length, 15);
    Equal(C0502.P4.MinEatingSpeed(piles, hours), Enumerable.Range(1, 12).First(v => piles.Sum(p => (p + v - 1) / v) <= hours), piles, hours);
    if (a.Length > 0) Equal(C0501.P2.Max(a), a.Max(), a);
    int peak = Next(1, 5); var hill = Enumerable.Range(0, peak + Next(2, 5)).Select(i => -Math.Abs(i - peak) * 3 + (i > peak ? 1 : 0)).ToArray();
    Equal(C0505.P1.PeakIndexInMountainArray(hill), peak, hill);
    Equal(C0505.I1.TernarySearchMax(0, 20, x => -(x - threshold) * (x - threshold)), threshold);
});
Once("Search ranges at the end of int", () =>
    Equal(C0502.P3.SearchRange([1, int.MaxValue, int.MaxValue], int.MaxValue), new[] { 1, 2 }));

// ---------- 06 Paradigms ----------

Check("Two pointers and windows", () => {
    var a = Ints(1, 8, 1, 6); int k = Next(1, a.Length), t = Next(1, 15); var s = Sorted(a);
    bool pair = s.Where((x, i) => s.Where((y, j) => i != j && x + y == t).Any()).Any();
    Equal(C0601.I1.HasPairWithSum(s, t), pair, s, t);
    if (pair) { var p = C0601.P1.TwoSum(s, t); Equal(p[0] != p[1], true); }
    Equal(C0601.I1.MaxSumWindow(a, k), Parts(a).Where(p => p.Length == k).Max(p => p.Sum()), a, k);
    Equal(C0601.I1.MinSubarrayLen(t, a), Parts(a).Where(p => p.Sum() >= t).Select(p => p.Length).DefaultIfEmpty().Min(), a, t);
    var b = Ints(0, 7, -4, 4); string Triples(IEnumerable<IEnumerable<int>> x) => string.Join("|", AsSet(x).Split('|').Distinct());
    Equal(AsSet(C0601.P3.ThreeSum(Copy(b))), Triples(Subsets(b).Where(x => x.Length == 3 && x.Sum() == 0)), b);
    string text = Letters(0, 8, "abc"), need = Letters(1, 3, "abc");
    var windows = (from i in Enumerable.Range(0, text.Length) from j in Enumerable.Range(i + 1, text.Length - i)
                   let w = text[i..j] where need.All(c => w.Count(x => x == c) >= need.Count(x => x == c)) select w).ToArray();
    string min = C0601.P4.MinWindow(text, need);
    Equal(min.Length, windows.Select(w => w.Length).DefaultIfEmpty().Min(), text, need); if (min != "") Equal(windows.Contains(min), true, text, need);
});
Check("Prefix sums", () => {
    var a = Ints(1, 8, -9, 9); int l = random.Next(a.Length), r = Next(l, a.Length - 1);
    Equal(new C0602.I1.PrefixSum(a).RangeSum(l, r), a[l..(r + 1)].Sum(), a, l, r);
    var g = Grid(-9, 9); int r1 = random.Next(g.Length), r2 = Next(r1, g.Length - 1), c1 = random.Next(g[0].Length), c2 = Next(c1, g[0].Length - 1);
    Equal(new C0602.I1.PrefixSum2D(g).Region(r1, c1, r2, c2), g[r1..(r2 + 1)].Sum(row => row[c1..(c2 + 1)].Sum()), g, r1, c1, r2, c2);
    int n = a.Length; var updates = Enumerable.Range(0, Next(0, 5)).Select(_ => { int x = random.Next(n); return new[] { x, Next(x, n - 1), Next(-5, 5) }; }).ToArray();
    Equal(C0602.I1.ApplyRangeUpdates(n, updates), Enumerable.Range(0, n).Select(i => updates.Where(u => u[0] <= i && i <= u[1]).Sum(u => u[2])), n, updates);
    var trips = Enumerable.Range(0, Next(1, 4)).Select(_ => { int x = Next(0, 8); return new[] { Next(1, 5), x, Next(x + 1, 10) }; }).ToArray(); int seats = Next(1, 10);
    Equal(C0602.P4.CarPooling(trips, seats), Enumerable.Range(0, 10).All(i => trips.Where(x => x[1] <= i && i < x[2]).Sum(x => x[0]) <= seats), trips, seats);
});
Check("Divide and conquer, backtracking", () => {
    var a = Ints(1, 8, -9, 9); int best = Parts(a).Max(p => p.Sum());
    Equal(C0603.I1.MaxSubArray(a), best, a); Equal(C0603.P2.Kadane(a), best, a);
    int b = Next(-3, 3), e = Next(0, 12); Equal(C0603.I1.Power(b, e), (long)Math.Pow(b, e), b, e);
    var d = Ints(1, 5, 1, 9).Distinct().ToArray(); string Lines(IEnumerable<IEnumerable<int>> x) => string.Join("|", x.Select(y => string.Join(",", y)).Order(StringComparer.Ordinal));
    Equal(Lines(C0604.I1.Permute(Copy(d))), Lines(Orders(d)), d);
    int n = Next(1, 6), k = Next(1, n); Equal(AsSet(C0604.I1.Combine(n, k)), AsSet(Subsets(Enumerable.Range(1, n).ToArray()).Where(s => s.Length == k)), n, k);
    var coins = Ints(1, 3, 2, 6).Distinct().ToArray(); int t = Next(1, 12);
    IEnumerable<int[]> Sums(int i, int rest) => rest == 0 ? [[]] : (i == coins.Length || rest < 0) ? [] :
        Sums(i, rest - coins[i]).Select(s => (int[])[coins[i], .. s]).Concat(Sums(i + 1, rest));
    var ways = Sums(0, t).ToArray();
    Equal(AsSet(C0604.P2.CombinationSum(Copy(coins), t)), AsSet(ways), coins, t);
    Equal(C0606.P3.CoinChange(coins, t), ways.Length == 0 ? -1 : ways.Min(w => w.Length), coins, t);
});
Once("Queens", () => Equal(Enumerable.Range(1, 7).Select(C0604.P3.TotalNQueens), new[] { 1, 0, 0, 2, 10, 4, 40 }));
Check("Greedy", () => {
    var spans = Enumerable.Range(0, Next(1, 6)).Select(_ => { int s = Next(0, 8); return new[] { s, Next(s + 1, 10) }; }).ToArray();
    int most = Subsets(Enumerable.Range(0, spans.Length).ToArray()).Where(s => s.All(i => s.All(j => i == j || spans[i][1] <= spans[j][0] || spans[j][1] <= spans[i][0]))).Max(s => s.Length);
    Equal(C0605.I1.MaxActivities(Clone(spans)), most, spans); Equal(C0605.P2.EraseOverlapIntervals(Clone(spans)), spans.Length - most, spans);
    var a = Ints(1, 7, 0, 3);
    var jumps = (from i in Enumerable.Range(0, a.Length) from j in Enumerable.Range(i, a.Length - i) where j - i <= a[i] select new[] { i, j, 1 }).ToArray();
    int last = Walks(a.Length, jumps, 0, a.Length)[^1];
    Equal(C0605.I1.CanJump(a), last != Inf, a); if (last != Inf) Equal(C0605.P3.Jump(a), last, a);
    var children = Ints(0, 5, 1, 5); var cookies = Ints(0, 5, 1, 5); var free = cookies.Order().ToList(); int fed = 0;
    foreach (int c in children.Order()) { int i = free.FindIndex(x => x >= c); if (i >= 0) { fed++; free.RemoveAt(i); } }
    Equal(C0605.P1.FindContentChildren(Copy(children), Copy(cookies)), fed, children, cookies);
    int n = Next(1, 5); var gas = Ints(n, n, 0, 5); var cost = Ints(n, n, 0, 5);
    bool Round(int s) { int tank = 0; for (int i = 0; i < n; i++) { tank += gas[(s + i) % n] - cost[(s + i) % n]; if (tank < 0) return false; } return true; }
    var starts = Enumerable.Range(0, n).Where(Round).ToArray(); int start = C0605.P4.CanCompleteCircuit(gas, cost);
    Equal(starts.Length == 0 ? start == -1 : starts.Contains(start), true, gas, cost, start);
});
Check("Dynamic programming", () => {
    int n = Next(1, 12); int Climb(int x) => x < 2 ? 1 : Climb(x - 1) + Climb(x - 2); Equal(C0606.P1.ClimbStairs(n), Climb(n), n);
    var a = Ints(0, 8, 0, 9); var picks = Subsets(Enumerable.Range(0, a.Length).ToArray()).ToArray();
    Equal(C0606.P2.Rob(a), picks.Where(s => s.Zip(s.Skip(1)).All(x => x.Second - x.First > 1)).Max(s => s.Sum(i => a[i])), a);
    int lis = Subsets(a).Where(s => s.Zip(s.Skip(1)).All(x => x.First < x.Second)).Max(s => s.Length);
    Equal(C0606.P5.LengthOfLIS(a), lis, a); Equal(C0606.P5b.LengthOfLISFast(a), lis, a);
    var weights = Ints(a.Length, a.Length, 1, 6); int room = Next(0, 15);
    Equal(C0606.P4.Knapsack(weights, a, room), picks.Where(s => s.Sum(i => weights[i]) <= room).Max(s => s.Sum(i => a[i])), weights, a, room);
    string p = Letters(0, 6), q = Letters(0, 6);
    int Common(int i, int j) => i == p.Length || j == q.Length ? 0 : p[i] == q[j] ? 1 + Common(i + 1, j + 1) : Math.Max(Common(i + 1, j), Common(i, j + 1));
    int Edit(int i, int j) => i == p.Length ? q.Length - j : j == q.Length ? p.Length - i : p[i] == q[j] ? Edit(i + 1, j + 1) :
        1 + Math.Min(Edit(i + 1, j + 1), Math.Min(Edit(i + 1, j), Edit(i, j + 1)));
    Equal(C0606.P6.LongestCommonSubsequence(p, q), Common(0, 0), p, q); Equal(C0606.P7.MinDistance(p, q), Edit(0, 0), p, q);
});

// ---------- 07 Strings, 08 Testing ----------

Check("Pattern matching", () => {
    string text = Letters(0, 12), p = Letters(1, 3), s = Letters(1, 8);
    var expected = Enumerable.Range(0, text.Length).Where(i => string.CompareOrdinal(text, i, p, 0, p.Length) == 0).ToArray();
    Equal(C0701.I1.KmpSearch(text, p), expected, text, p); Equal(C0701.I2.RabinKarp(text, p), expected, text, p);
    Equal(C0701.I3.ZSearch(text, p), expected, text, p); Equal(C0701.P1.StrStr(text, p), text.IndexOf(p, StringComparison.Ordinal), text, p);
    Equal(C0701.P3.FindAnagrams(text, p), Enumerable.Range(0, Math.Max(0, text.Length - p.Length + 1)).Where(i => text.Substring(i, p.Length).Order().SequenceEqual(p.Order())), text, p);
    Equal(C0701.P2.RepeatedSubstringPattern(s), Enumerable.Range(1, s.Length - 1).Any(k => s.Length % k == 0 && string.Concat(Enumerable.Repeat(s[..k], s.Length / k)) == s), s);
    Equal(C0701.I3.ZFunction(s), s.Select((_, i) => Enumerable.Range(0, s.Length - i).TakeWhile(k => s[k] == s[i + k]).Count()), s);
});
Once("Testing your solution", () => {
    Equal(C0803.I1.FindMismatch(1, 5), null); Equal(C0803.I1.FindMismatch(-5, 5) != null, true); Equal(C0803.P1b.FindLowerBoundBug() != null, true);
});

// ---------- The short examples must run without an exception ----------

var output = Console.Out;
Console.SetOut(TextWriter.Null);
foreach (var type in typeof(TreeNode).Assembly.GetTypes().Where(t => t.Namespace is ['C', '0', ..]))
    if (type.GetMethod("Run") is { } run) Once($"{type.FullName}.Run", () => run.Invoke(null, null));
Console.SetOut(output);

Console.WriteLine(failures == 0 ? $"OK: {checks} checks passed" : $"{failures} of {checks} checks failed");
return failures == 0 ? 0 : 1;
