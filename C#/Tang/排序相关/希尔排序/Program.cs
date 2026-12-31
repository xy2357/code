namespace 希尔排序
{
    internal class Program
    {
        static void Main(string[] args)
        {
            int[] arr = new int[] { 8, 7, 1, 5, 4, 2, 6, 3, 9 };
            arr = ShellSort(arr);
            foreach (var item in arr)
            {
                Console.WriteLine(item);
            }
        }

        public static int[] InsertionSort(int[] arr)
        {
            for (int i = 1; i < arr.Length; i++)
            {
                int sortIndex = i - 1;
                int noSortFirst = arr[i];

                while (sortIndex >= 0 && arr[sortIndex] > noSortFirst)
                {
                    arr[sortIndex + 1] = arr[sortIndex];
                    --sortIndex;
                }
                arr[sortIndex + 1] = noSortFirst;
            }
            return arr;
        }

        public static int[] ShellSort(int[] arr)
        {
            for (int step = arr.Length / 2; step >0; step /= 2)
            {
                for (int i = 1; i < arr.Length; i++)
                {
                    int sortIndex = i - step;
                    int noSottFirst = arr[i];

                    while (sortIndex >= 0 && arr[sortIndex] > noSottFirst)
                    {
                        arr[sortIndex + step] = arr[sortIndex];
                        sortIndex -= step;
                    }
                    arr[sortIndex + step] = noSottFirst;
                }
            }
            return arr;
        }
    }
}
