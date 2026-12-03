namespace 第七关_位运算
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Random r = new Random();
            Console.WriteLine(SafeParseOrRandom("12", r));
            Console.WriteLine(SafeParseOrRandom("s", r));
        }

        static int SafeParseOrRandom(string input, Random r)
        {
            try
            {
                return int.Parse(input);
            }
            catch
            {
                return r.Next(1, 11);
            }
        }
    }
}
