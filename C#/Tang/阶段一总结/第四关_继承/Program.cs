namespace 第四关_继承
{
    internal class Program
    {
        static void Main(string[] args)
        {
        }

        void CheckMonsters(Monster[] list)
        {
            foreach (var monster in list)
            {
                if (monster is Boss boss)
                {
                    boss.CastUltimate();
                }
            }
        }
    }

    class Monster
    {
        public string Name;

        public Monster(string name)
        {
            Name = name;
        }
    }

    class Boss : Monster
    {
        public int Shield;

        public Boss(string name, int shield) : base(name)
        {
            Shield = shield;
        }

        public void CastUltimate()
        {

        }
    }
}
