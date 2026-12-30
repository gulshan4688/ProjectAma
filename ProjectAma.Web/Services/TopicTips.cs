namespace ProjectAma.Web.Services;

// Monday's reading list in the plan: what to revise before the week's questions.
public static class TopicTips
{
    private static readonly Dictionary<string, string[]> Tips = new()
    {
        ["Basics"] = ["I/O, data types, loops and functions", "Big-O counting", "Recursion: base case and call stack", "Hashing with arrays and hash maps"],
        ["Sorting"] = ["Selection, bubble and insertion sort invariants", "Merge sort: divide and merge", "Quick sort partitioning", "Stability and complexity of each"],
        ["Arrays"] = ["Two pointers and prefix sums", "Kadane's algorithm", "Dutch national flag", "Hash map for subarray sums"],
        ["Binary Search"] = ["lo/hi invariant, lower and upper bound", "Rotated arrays", "Binary search on the answer", "2D matrix as a 1D array"],
        ["Strings"] = ["String operations and their cost", "Frequency arrays", "Expand around center"],
        ["LinkedList"] = ["Node class and dummy node", "Iterative and recursive reversal", "Fast and slow pointers", "Doubly linked list prev pointers"],
        ["Recursion"] = ["Pick / not-pick", "Backtracking: undo after recursing", "Skipping duplicates after sorting", "Recursion-tree complexity"],
        ["Bit Manipulation & Math"] = ["& | ^ ~ << >>", "n & (n − 1) and set-bit counting", "XOR tricks", "Sieve and prime factorisation"],
        ["Stack and Queues"] = ["Stack and queue from arrays and lists", "Infix, prefix and postfix conversions", "Monotonic stack: next greater/smaller", "LRU: hash map + doubly linked list"],
        ["Sliding Window & Two Pointer"] = ["Fixed-size window", "Variable window: expand, then shrink", "exactly(k) = atMost(k) − atMost(k − 1)"],
        ["Heaps"] = ["Max-heap and min-heap", "Heapify and heap operations", "Top-K with a size-k heap", "Two heaps for a running median"],
        ["Greedy Algorithms"] = ["Sort, then pick greedily", "Exchange argument", "Interval scheduling"],
        ["Binary Trees"] = ["Recursive and iterative traversals", "Level-order BFS", "Height-based recursion", "Views using (column, row) maps"],
        ["Binary Search Trees"] = ["BST invariant; inorder is sorted", "Search, insert, delete", "Successor and predecessor"],
        ["Graphs"] = ["Adjacency list, BFS, DFS, visited array", "Topological sort (Kahn)", "Dijkstra, Bellman-Ford, Floyd-Warshall", "DSU and MST (Prim, Kruskal)", "Bridges, articulation points, Kosaraju"],
        ["Dynamic Programming"] = ["State, transition, base case", "Memoization → tabulation → space optimisation", "Subsequence and knapsack patterns", "String DP: LCS, edit distance", "Stocks, LIS, partition DP"],
        ["Tries"] = ["Trie node: children[26] + end flag", "Insert, search, startsWith", "Bitwise trie for max XOR"],
        ["Strings (Advanced)"] = ["Rolling hash (Rabin-Karp)", "Z-function", "KMP prefix function"]
    };

    public static string For(string topic) => string.Join("; ", Tips.GetValueOrDefault(topic, []));
}
