namespace Lesson11_练习题2
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Monster monster = new Monster();
            Player player = new Player();
            Achievement achievement = new Achievement();
            UI ui = new UI();
            monster.action += player.AddMoney;
            monster.action += ui.Update;
            monster.action += achievement.AddMonsterKilled;

            monster.Dead();
        }
    }

    class Monster
    {
        public Action<Monster> action;
        public int money = 10;

        public void Dead()
        {
            Console.WriteLine("怪物死了");
            if (action != null)
            {
                action.Invoke(this);
            }
            action = null;
        }
    }

    class Player
    {
        public int Money { get; set; }
        public void AddMoney(Monster monster)
        {
            Money += monster.money;
            Console.WriteLine($"现在有{Money}钱");
        }
    }

    class UI
    {
        public void Update(Monster monster)
        {
            Console.WriteLine("更新UI数据");
        }
    }

    class Achievement
    {
        public int MonstersKilled { get; set; }

        public void AddMonsterKilled(Monster monster)
        {
            MonstersKilled +=1;
            Console.WriteLine("杀死怪物数量增加1");
        }
    }
}
