namespace Lesson15_练习题
{
    internal class Program
    {
        static void Main(string[] args)
        {
            List<Monster> monsters = new List<Monster>();
            Monster a = new Monster(1, 1, 1);
            Monster b = new Monster(2, 2, 2);
            Monster c = new Monster(3, 3, 3);
            Monster d = new Monster(4, 4, 4);

            monsters.Add(a);
            monsters.Add(b);
            monsters.Add(c);
            monsters.Add(d);

            monsters.Sort();

            int num = int.Parse(Console.ReadLine());
            switch (num)
            {
                case 1:
                    monsters.
                    break;
                case 2:
                    break;
                case 3:
                    break;
                default:
                    break;
            }
        }
    }

    class Monster : IComparable
    {
        public int Atk { get; set; }
        public int Def { get; set; }
        public int Hp { get; set; }
        
        public Monster(int hp,int atk, int def)
        {
            Hp = hp;
            Atk = atk;
            Def = def;
        }

        public int AtkCompareTo(object? obj)
        {
            return Atk.CompareTo(obj);
        }

        public int DefCompareTo(object? obj)
        {
            return Def.CompareTo(obj);
        }

        public int CompareTo(object? obj)
        {
            return Hp.CompareTo(obj);
        }
    }

    class MonsterList : IComparable
    {

    }
}
