namespace 第二关_递归和排序
{
    internal class Program
    {
        static void Main(string[] args)
        {
            //string? input = Console.ReadLine();
            //int[] nums = input.Split(" ").Select(int.Parse).ToArray();
            //Sort.PopSort(nums);
            //Console.WriteLine();

            int[] nums = { 33, 45, 12, 65, 22, 2, 65, 32 };
            //Sort.SelectSort(nums);
            Sort.BubbleSort(nums);
            Console.WriteLine();
            Console.WriteLine(SumTo(4));
        }

        static int SumTo(int n)
        {
            if (n <= 1)
            {
                return 1;
            }
            return n + SumTo(n - 1);
        }
    }

    class Sort()
    {
        public static void BubbleSort(int[] nums)
        {
            for (int i = 0; i < nums.Length - 1; i++)
            {
                bool isSort = false;
                for (int j = 0; j < nums.Length - 1 - i; j++)
                {
                    if (nums[j] > nums[j + 1])
                    {
                        (nums[j], nums[j + 1]) = (nums[j + 1], nums[j]);
                        isSort = true;
                    }
                }

                if (isSort == false)
                {
                    return;
                }

            }

            foreach (var num in nums)
            {
                Console.Write(num + " ");
            }
        }

        public static void SelectSort(int[] nums)
        {
            for (int i = 0; i < nums.Length - 1; i++)
            {
                int maxIndex = i;
                for (int j = i + 1; j < nums.Length; j++)
                {
                    if (nums[j] < nums[maxIndex])
                    {
                        maxIndex = j;
                    }
                }
                int temp = nums[i];
                nums[i] = nums[maxIndex];
                nums[maxIndex] = temp;
            }

            foreach (var num in nums)
            {
                Console.Write(num + " ");
            }
        }
    }

}
