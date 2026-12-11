using System;
using System.Collections.Generic;

namespace SortSearchSimulator
{
    // A "probe" watches an algorithm while it runs.
    //   SortCounter / SearchCounter / SearchRecorder : count or record the steps.
    //   NoSortProbe / NoSearchProbe                  : do nothing, used for timing.
    // Probes are structs, so the JIT compiles a separate version of each algorithm
    // for each probe. The empty calls can be removed, which keeps timing fair.

    public interface ISortProbe
    {
        void Compare();
        void Move();

        // Quick Sort information
        void Pivot(int low, int high, int pivotIndex, int pivotValue);

        // Heap Sort information
        void HeapStep(int heapSize, int parent, int child);
    }
    public struct NoSortProbe : ISortProbe
    {
        public void Compare() { }
        public void Move() { }

        public void Pivot(int low, int high, int pivotIndex, int pivotValue) { }

        public void HeapStep(int heapSize, int parent, int child) { }
    }

    public struct SortCounter : ISortProbe
    {
        public long Comparisons;
        public long Moves;

        public void Compare() { Comparisons++; }
        public void Move() { Moves++; }

        public void Pivot(int low, int high, int pivotIndex, int pivotValue) { }

        public void HeapStep(int heapSize, int parent, int child) { }
    }
        
    // public class SortFrame
    // {
    //     public int[] values;
    //     public long operation;
    //     public string action;
    // }

    // public struct SortRecorder : ISortProbe
    // {
    //     public List<SortFrame> Frames;

    //     private int[] array;
    //     private long totalOperations;
    //     private long interval;
    //     private long operations;
    //     private const int MaxFrames = 180;

    //     public SortRecorder(int[] source, long expectedOperations)
    //     {
    //         array = source;
    //         totalOperations = expectedOperations;
    //         interval = Math.Max(1, expectedOperations / (MaxFrames - 1));
    //         operations = 0;
    //         Frames = new List<SortFrame>();

    //         Capture("Initial unsorted state");
    //     }

    //     public void Compare()
    //     {
    //         operations++;

    //         if (operations >= interval *
    //             (Frames.Count))
    //         {
    //             Capture("Comparing elements");
    //         }
    //     }

    //     public void Move()
    //     {
    //         operations++;

    //         if (operations >= interval *
    //             (Frames.Count))
    //         {
    //             Capture("Moving or updating elements");
    //         }
    //     }

    //     private void Capture(string description)
    //     {
    //         Frames.Add(new SortFrame
    //         {
    //             values = (int[])array.Clone(),
    //             operation = operations,
    //             action = description
    //         });
    //     }

    //     public void Finish()
    //     {
    //         // Always preserve the final sorted state.
    //         if (Frames.Count == 0 ||
    //             !ArraysEqual(Frames[Frames.Count - 1].values, array))
    //         {
    //             Capture("Sorting completed");
    //         }
    //         else
    //         {
    //             Frames[Frames.Count - 1].action = "Sorting completed";
    //         }
    //     }

    //     private static bool ArraysEqual(int[] a, int[] b)
    //     {
    //         if (a.Length != b.Length) return false;

    //         for (int i = 0; i < a.Length; i++)
    //             if (a[i] != b[i]) return false;

    //         return true;
    //     }
    // }



    public class SortFrame
    {
        public int[] values;
        public long operation;
        public string action;

        // Algorithm-specific information
        public string algorithm;

        // Quick Sort
        public int low;
        public int high;
        public int pivotIndex;
        public int pivotValue;

        // Heap Sort
        public int heapSize;
        public int parent;
        public int child;
    }
    public struct SortRecorder : ISortProbe
    {
        public List<SortFrame> Frames;

        private int[] array;
        private long interval;
        private long operations;
        private long nextCaptureAt;

        private const int MaxFrames = 180;

        public SortRecorder(int[] source, long expectedOperations)
        {
            array = source;

            interval = Math.Max(
                1,
                (expectedOperations + MaxFrames - 2) / (MaxFrames - 1)
            );

            operations = 0;
            nextCaptureAt = interval;

            Frames = new List<SortFrame>();

            Capture("Initial unsorted state", "General");
        }

        public void Compare()
        {
            operations++;
            TryCapture("Comparing elements", "General");
        }

        public void Move()
        {
            operations++;
            TryCapture("Moving or updating elements", "General");
        }

        public void Pivot(int low, int high, int pivotIndex, int pivotValue)
        {
            operations++;

            CaptureSpecial(
                "Quick Sort: selecting and partitioning around pivot " + pivotValue,
                "Quick",
                low,
                high,
                pivotIndex,
                pivotValue,
                0,
                -1,
                -1
            );
        }

        public void HeapStep(int heapSize, int parent, int child)
        {
            operations++;

            CaptureSpecial(
                "Heap Sort: comparing parent " + parent +
                " with child " + child,
                "Heap",
                0,
                heapSize - 1,
                -1,
                0,
                heapSize,
                parent,
                child
            );
        }

        private void TryCapture(string description, string algorithm)
        {
            if (Frames.Count >= MaxFrames - 1)
                return;

            if (operations < nextCaptureAt)
                return;

            Capture(description, algorithm);
            nextCaptureAt += interval;
        }

        private void Capture(string description, string algorithm)
        {
            Frames.Add(new SortFrame
            {
                values = (int[])array.Clone(),
                operation = operations,
                action = description,
                algorithm = algorithm
            });
        }

        private void CaptureSpecial(
            string description,
            string algorithm,
            int low,
            int high,
            int pivotIndex,
            int pivotValue,
            int heapSize,
            int parent,
            int child)
        {
            if (Frames.Count >= MaxFrames - 1)
                return;

            Frames.Add(new SortFrame
            {
                values = (int[])array.Clone(),
                operation = operations,
                action = description,
                algorithm = algorithm,
                low = low,
                high = high,
                pivotIndex = pivotIndex,
                pivotValue = pivotValue,
                heapSize = heapSize,
                parent = parent,
                child = child
            });
        }

        public void Finish()
        {
            if (Frames.Count > 0 &&
                ArraysEqual(Frames[Frames.Count - 1].values, array))
            {
                Frames[Frames.Count - 1].action = "Sorting completed";
                return;
            }

            if (Frames.Count < MaxFrames)
            {
                Capture("Sorting completed", "General");
            }
            else
            {
                Frames[Frames.Count - 1] = new SortFrame
                {
                    values = (int[])array.Clone(),
                    operation = operations,
                    action = "Sorting completed",
                    algorithm = "General"
                };
            }
        }

        private static bool ArraysEqual(int[] a, int[] b)
        {
            if (a.Length != b.Length)
                return false;

            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i])
                    return false;
            }

            return true;
        }
    }













    public interface ISearchProbe
    {
        // The element at 'index' is checked while low..high is still being searched.
        void Check(int low, int index, int high);
    }

    public struct NoSearchProbe : ISearchProbe
    {
        public void Check(int low, int index, int high) { }
    }

    public struct SearchCounter : ISearchProbe
    {
        public long Checks;
        public void Check(int low, int index, int high) { Checks++; }
    }

    public struct SearchRecorder : ISearchProbe
    {
        public List<int[]> Steps;
        public void Check(int low, int index, int high)
        {
            Steps.Add(new int[] { low, index, high });
        }
    }

    public static class Searches
    {
        // Works on any list. Returns the position, or -1 if not found.
        public static int Linear<T>(int[] a, int target, ref T probe) where T : struct, ISearchProbe
        {
            for (int i = 0; i < a.Length; i++)
            {
                probe.Check(i, i, a.Length - 1);
                if (a[i] == target) return i;
            }
            return -1;
        }

        // Works only on a sorted list. Returns the position, or -1 if not found.
        public static int Binary<T>(int[] a, int target, ref T probe) where T : struct, ISearchProbe
        {
            int low = 0, high = a.Length - 1;
            while (low <= high)
            {
                int mid = low + (high - low) / 2;
                probe.Check(low, mid, high);
                if (a[mid] == target) return mid;
                if (a[mid] < target) low = mid + 1;
                else high = mid - 1;
            }
            return -1;
        }
    }

    public enum SortKind { Bubble, Selection, Insertion, Merge, Quick, Heap }

    public static class Sorts
    {
        public static void Run<T>(SortKind kind, int[] a, ref T probe) where T : struct, ISortProbe
        {
            switch (kind)
            {
                case SortKind.Bubble: Bubble(a, ref probe); break;
                case SortKind.Selection: Selection(a, ref probe); break;
                case SortKind.Insertion: Insertion(a, ref probe); break;
                case SortKind.Merge: Merge(a, ref probe); break;
                case SortKind.Quick: Quick(a, 0, a.Length - 1, ref probe); break;
                case SortKind.Heap: Heap(a, ref probe); break;
                default: throw new ArgumentOutOfRangeException("kind");
            }
        }

        // A swap writes two array elements, so it counts as two moves.
        private static void Swap<T>(int[] a, int i, int j, ref T probe) where T : struct, ISortProbe
        {
            int temp = a[i];
            a[i] = a[j];
            a[j] = temp;
            probe.Move();
            probe.Move();
        }

        private static void Bubble<T>(int[] a, ref T probe) where T : struct, ISortProbe
        {
            for (int end = a.Length - 1; end > 0; end--)
            {
                bool swapped = false;
                for (int i = 0; i < end; i++)
                {
                    probe.Compare();
                    if (a[i] > a[i + 1])
                    {
                        Swap(a, i, i + 1, ref probe);
                        swapped = true;
                    }
                }
                if (!swapped) return;   // already sorted: this gives the O(n) best case
            }
        }

        private static void Selection<T>(int[] a, ref T probe) where T : struct, ISortProbe
        {
            for (int i = 0; i < a.Length - 1; i++)
            {
                int min = i;
                for (int j = i + 1; j < a.Length; j++)
                {
                    probe.Compare();
                    if (a[j] < a[min]) min = j;
                }
                if (min != i) Swap(a, i, min, ref probe);
            }
        }

        private static void Insertion<T>(int[] a, ref T probe) where T : struct, ISortProbe
        {
            for (int i = 1; i < a.Length; i++)
            {
                int value = a[i];
                int j = i - 1;
                while (j >= 0)
                {
                    probe.Compare();
                    if (a[j] <= value) break;
                    a[j + 1] = a[j];
                    probe.Move();
                    j--;
                }
                if (j + 1 != i)
                {
                    a[j + 1] = value;
                    probe.Move();
                }
            }
        }

        private static void Merge<T>(int[] a, ref T probe) where T : struct, ISortProbe
        {
            MergeRange(a, new int[a.Length], 0, a.Length - 1, ref probe);
        }

        private static void MergeRange<T>(int[] a, int[] temp, int low, int high, ref T probe)
            where T : struct, ISortProbe
        {
            if (low >= high) return;
            int mid = low + (high - low) / 2;
            MergeRange(a, temp, low, mid, ref probe);
            MergeRange(a, temp, mid + 1, high, ref probe);

            int left = low, right = mid + 1;
            for (int k = low; k <= high; k++)
            {
                bool takeLeft;
                if (left > mid) takeLeft = false;
                else if (right > high) takeLeft = true;
                else
                {
                    probe.Compare();
                    takeLeft = a[left] <= a[right];   // <= keeps the sort stable
                }
                temp[k] = takeLeft ? a[left++] : a[right++];
                probe.Move();
            }
            for (int k = low; k <= high; k++)
            {
                a[k] = temp[k];
                probe.Move();
            }
        }

        // The pivot is the middle element. Recursing only into the smaller part
        // keeps the call stack at O(log n), even in the O(n^2)-time worst case.
        // private static void Quick<T>(int[] a, int low, int high, ref T probe) where T : struct, ISortProbe
        // {
        //     while (low < high)
        //     {
        //         int pivot = a[low + (high - low) / 2];
        //         int i = low, j = high;
        //         while (i <= j)
        //         {
        //             probe.Compare();
        //             while (a[i] < pivot) { i++; probe.Compare(); }
        //             probe.Compare();
        //             while (a[j] > pivot) { j--; probe.Compare(); }
        //             if (i <= j)
        //             {
        //                 if (i != j) Swap(a, i, j, ref probe);
        //                 i++;
        //                 j--;
        //             }
        //         }
        //         if (j - low < high - i)
        //         {
        //             Quick(a, low, j, ref probe);
        //             low = i;
        //         }
        //         else
        //         {
        //             Quick(a, i, high, ref probe);
        //             high = j;
        //         }
        //     }
        // }


        private static void Quick<T>(
            int[] a,
            int low,
            int high,
            ref T probe)
            where T : struct, ISortProbe
        {
            while (low < high)
            {
                int pivotIndex = low + (high - low) / 2;
                int pivot = a[pivotIndex];

                // Record the pivot and current partition.
                probe.Pivot(low, high, pivotIndex, pivot);

                int i = low;
                int j = high;

                while (i <= j)
                {
                    while (i <= high)
                    {
                        probe.Compare();

                        if (a[i] >= pivot)
                            break;

                        i++;
                    }

                    while (j >= low)
                    {
                        probe.Compare();

                        if (a[j] <= pivot)
                            break;

                        j--;
                    }

                    if (i <= j)
                    {
                        if (i != j)
                            Swap(a, i, j, ref probe);

                        i++;
                        j--;
                    }
                }

                // Process the smaller partition recursively.
                // Continue with the larger partition iteratively.
                if (j - low < high - i)
                {
                    if (low < j)
                        Quick(a, low, j, ref probe);

                    low = i;
                }
                else
                {
                    if (i < high)
                        Quick(a, i, high, ref probe);

                    high = j;
                }
            }
        }
        private static void Heap<T>(
            int[] a,
            ref T probe)
            where T : struct, ISortProbe
        {
            // Step 1: Build the max heap.
            for (int i = a.Length / 2 - 1; i >= 0; i--)
            {
                SiftDown(a, i, a.Length, ref probe);
            }

            // Step 2: Move the largest element to the sorted end.
            for (int end = a.Length - 1; end > 0; end--)
            {
                Swap(a, 0, end, ref probe);

                // Restore the max heap, excluding the sorted elements.
                SiftDown(a, 0, end, ref probe);
            }
        }

        private static void SiftDown<T>(
            int[] a,
            int root,
            int size,
            ref T probe)
            where T : struct, ISortProbe
        {
            while (2 * root + 1 < size)
            {
                int child = 2 * root + 1;

                // Record the relationship between parent and left child.
                probe.HeapStep(size, root, child);

                if (child + 1 < size)
                {
                    // Record the relationship with the right child too.
                    probe.HeapStep(size, root, child + 1);

                    probe.Compare();

                    if (a[child + 1] > a[child])
                        child++;
                }

                probe.HeapStep(size, root, child);

                probe.Compare();

                if (a[root] >= a[child])
                    return;

                Swap(a, root, child, ref probe);

                root = child;
            }
        }
    }
}
