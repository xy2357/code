namespace 字符串相关方法
{
    internal class Program
    {
        static void Main(string[] args)
        {
            string str1 = "我爱你中国";
            Console.WriteLine(str1.Substring(3,2));
            Console.WriteLine(str1.Replace("中国","美国"));

            string str2 = "1|2|3|4|5|6|7";
            string[] strs = str2.Split('|');
            string str3 = "";
            for (int i = 0; i < strs.Length; i++)
            {
                str3 += int.Parse(strs[i]) + 1;
                if (i != strs.Length - 1)
                {
                    str3 += '|';
                }
            }

            Console.WriteLine("请输入：");
            string? str4 = Console.ReadLine();
            Reverse(str4);
        }

        public static string Reverse(string str)
        {
            char[] chars = str.ToCharArray();
            //string str5 = "";
            for (int i = 0; i < chars.Length / 2; i++)
            {
                //交换
                //char temp = chars[i];
                //chars[i] = chars[chars.Length - 1 - i];
                //chars[chars.Length - 1 - i] = temp;

                chars[i] = (char)(chars[i] + chars[chars.Length - 1 - i]);
                chars[chars.Length - 1 - i] = (char)(chars[i] - chars[chars.Length - 1 - i]);
                chars[i] = (char)(chars[i] - chars[chars.Length - 1 - i]);
            }

            //for (int i = 0; i < chars.Length; i++)
            //{
            //    Console.Write(chars[i]);
            //    str5 += chars[i];
            //}
            //return str5;

            string str5 = new string(chars);
            Console.WriteLine(str5);
            return str5;
        }
    }
}
