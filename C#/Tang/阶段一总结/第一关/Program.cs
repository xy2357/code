namespace 第一关
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("Hello, World!");
        }
    }
    static class Cal
    {
        public static float CalPartyDamage(out int maxHit, float rate, int bonus = 10, params int[] hits)
        {
            maxHit = 0;
            int totalHit = 0;
            foreach (var hit in hits)
            {
                if (hit > maxHit)
                {
                    maxHit = hit;
                }
                totalHit += hit;
            }
            return (totalHit + bonus) * rate;
        }
    }
}
