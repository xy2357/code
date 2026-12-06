namespace Lesson7_练习题
{
    internal class Program
    {
        static void Main(string[] args)
        {
            #region 习题一
            //List<int> list = new List<int>();
            //for (int i = 10; i > 0; i--)
            //{
            //    list.Add(i);
            //}

            //list.RemoveAt(4);
            //foreach (var item in list)
            //{
            //    Console.WriteLine(item);
            //}
            #endregion

            #region 习题二
            Boss b1 = new Boss();
            Boss b2 = new Boss();
            Gablin g1 = new Gablin();
            Gablin g2 = new Gablin();

            foreach (var monster in Monster.Monsters)
            {
                monster.Attack();
            }
            #endregion
        }
    }

    abstract class Monster
    {
        private static List<Monster> monsters = new List<Monster>();

        protected Monster()
        {
            monsters.Add(this);
        }

        public static List<Monster>? Monsters
        {
            get { return monsters; }
        }

        public abstract void Attack();
    }

    class Boss : Monster
    {
        public override void Attack()
        {
            Console.WriteLine("Boss攻击");
        }
    }
    class Gablin : Monster
    {
        public override void Attack()
        {
            Console.WriteLine("Gablin攻击");
        }
    }
}
