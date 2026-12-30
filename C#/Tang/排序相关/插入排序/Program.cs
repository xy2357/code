namespace 插入排序
{
    internal class Program
    {
        static void Main(string[] args)
        {
            int[] arr = new int[] { 8, 7, 1, 5, 4, 2, 6, 3, 9 };
            for (int i = 1; i < arr.Length; i++)
            {
                int sortIndex = i - 1;
                int noSortNum = arr[i];

                while (sortIndex >= 0 && arr[sortIndex] > noSortNum)
                {
                    arr[sortIndex + 1] = arr[sortIndex];
                    --sortIndex;
                }
                arr[sortIndex + 1] = noSortNum;
            }

            foreach (var item in arr)
            {
                Console.WriteLine(item);
            }
        }
    }
}
