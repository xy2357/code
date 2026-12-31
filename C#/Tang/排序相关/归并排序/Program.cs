namespace 归并排序
{
    internal class Program
    {
        static void Main(string[] args)
        {
            int[] arr = new int[] { 8, 7, 1, 5, 4, 2, 6, 3, 9 };
            arr = Merge(arr);
            foreach (var item in arr)
            {
                Console.WriteLine(item);
            }
        }
        static int[] Sort(int[] leftArr, int[] rightArr)
        {
            foreach (var item in leftArr)
            {
                Console.Write("leftArr");
                Console.Write(item + " ");
            }

            foreach (var item in rightArr)
            {
                Console.Write("rightArr");
                Console.Write(item + " ");
            }

            Console.WriteLine();

            int[] arr = new int[leftArr.Length + rightArr.Length];
            int leftIndex = 0;
            int rightIndex = 0;

            for (int i = 0; i < leftArr.Length + rightArr.Length; i++)
            {
                if (leftIndex >= leftArr.Length)
                {
                    arr[i] = rightArr[rightIndex];
                    rightIndex++;
                }
                else if (rightIndex >= rightArr.Length)
                {
                    arr[i] = leftArr[leftIndex];
                    leftIndex++;
                }
                else if (leftArr[leftIndex] <= rightArr[rightIndex])
                {
                    arr[i] = leftArr[leftIndex];
                    leftIndex++;
                }
                else if (rightArr[rightIndex] <= leftArr[leftIndex])
                {
                    arr[i] = rightArr[rightIndex];
                    rightIndex++;
                }
            }
            return arr;
        }

        static int[] Merge(int[] array)
        {
            if (array.Length < 2)
            {
                return array;
            }
            int mid = array.Length / 2;
            int[] leftArr = new int[mid];
            int[] rightArr = new int[array.Length - mid];

            for (int i = 0; i < array.Length; i++)
            {
                if (i < mid)
                {
                    leftArr[i] = array[i];
                }
                else
                {
                    rightArr[i - mid] = array[i];
                }
            }

            return Sort(Merge(leftArr), Merge(rightArr));
        }
    }
}
