namespace Lesson15_练习题
{
    internal class Program
    {
        static void Main(string[] args)
        {
            List<Monster> monsters = new List<Monster>();
            Monster d = new Monster("d", 4, 4, 4);
            Monster b = new Monster("b", 2, 2, 2);
            Monster g = new Monster("g", 7, 7, 7);
            Monster a = new Monster("a", 1, 1, 1);
            Monster h = new Monster("h", 8, 8, 8);
            Monster c = new Monster("c", 3, 3, 3);
            Monster e = new Monster("e", 5, 5, 5);
            Monster f = new Monster("f", 6, 6, 6);

            monsters.Add(d);
            monsters.Add(b);
            monsters.Add(g);
            monsters.Add(a);
            monsters.Add(h);
            monsters.Add(c);
            monsters.Add(e);
            monsters.Add(f);

            int num = int.Parse(Console.ReadLine());

            switch (num)
            {
                case 1:
                    monsters.Sort(SortByAtk);
                    break;
                case 2:
                    monsters.Sort(SortByDef);
                    break;
                case 3:
                    monsters.Sort(SortByHp);
                    break;
                case 4:
                    for (int i = 0; i < monsters.Count / 2; i++)
                    {
                        (monsters[i], monsters[monsters.Count - 1 - i]) = (monsters[monsters.Count - 1 - i], monsters[i]);
                    }
                    break;
                default:
                    break;
            }

            foreach (var monster in monsters)
            {
                Console.WriteLine(monster.Name);
            }
        }

        static int SortByHp(Monster a, Monster b)
        {
            if (a.Hp > b.Hp)
            {
                return 1;
            }
            else
            {
                return -1;
            }
        }

        static int SortByAtk(Monster a, Monster b)
        {
            if (a.Atk > b.Atk)
            {
                return 1;
            }
            else
            {
                return -1;
            }
        }

        static int SortByDef(Monster a, Monster b)
        {
            if (a.Def > b.Def)
            {
                return 1;
            }
            else
            {
                return -1;
            }
        }
    }

    class Monster
    {
        public string Name { get; set; }
        public int Atk { get; set; }
        public int Def { get; set; }
        public int Hp { get; set; }

        public Monster(string name, int hp,int atk, int def)
        {
            Name = name;
            Hp = hp;
            Atk = atk;
            Def = def;
        }
    }
}
