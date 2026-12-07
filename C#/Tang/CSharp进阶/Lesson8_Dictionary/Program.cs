namespace Lesson8_Dictionary
{
    internal class Program
    {
        static void Main(string[] args)
        {
            int value = int.Parse(Console.ReadLine());
            Console.WriteLine(NumIntTransferString(value));

            //string str = "Welcome to Unity World!";
            //foreach (KeyValuePair<char,int> item in CountLetters(str))
            //{
            //    Console.WriteLine($"字母{item.Key}有{item.Value}个");
            //}

        }

        static string NumIntTransferString(int value)
        {
            if (value < 0 || value > 999)
            {
                return "请输入不超过三位的非负数字";
            }

            Dictionary<int, string> d1 = new Dictionary<int, string>();
            d1.Add(0, "〇");
            d1.Add(1, "壹");
            d1.Add(2, "貳");
            d1.Add(3, "叁");
            d1.Add(4, "肆");
            d1.Add(5, "伍");
            d1.Add(6, "陆");
            d1.Add(7, "柒");
            d1.Add(8, "捌");
            d1.Add(9, "玖");

            List<int> numList = new List<int>();
            List<string> stringList = new List<string>();
            string strNum = "";

            do
            {
                numList.Add(value % 10);
                value = value / 10;
            } while (value > 0);

            for (int i = numList.Count - 1; i >= 0; i--)
            {
                strNum += d1[numList[i]];
            }

            return strNum;
        }

        static Dictionary<char, int> CountLetters(string str)
        {
            str = str.ToLower();
            Dictionary<char, int> countLetters = new Dictionary<char, int>();

            foreach (char letter in str)
            {
                if (letter >= 'a' && letter <= 'z')
                {
                    if (countLetters.ContainsKey(letter))
                    {
                        countLetters[letter] += 1;
                    }
                    else
                    {
                        countLetters.Add(letter, 1);
                    }
                }

            }

            return countLetters;
        }
    }
}
