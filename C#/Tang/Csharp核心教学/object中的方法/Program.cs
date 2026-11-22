namespace object中的方法
{
    class Player
    {
        public string Name { get; set; }
        public int Hp { get; set; }
        public int Atk { get; set; }
        public int Def { get; set; }

        public Player(string name, int hp, int atk, int def)
        {
            Name = name;
            Hp = hp;
            Atk = atk;
            Def = def;
        }

        public override string ToString()
        {
            return string.Format("玩家{0}，血量{1}，攻击力{2}，防御力{3}", Name,Hp,Atk,Def);
        }
    }

    class Monster(int atk, int def, int hp, string skill)
    {
        public int Atk { get; set; } = atk;
        public int Def { get; set; } = def;
        public int Hp { get; set; } = hp;
        public string Skill { get; set; } = skill;
         
        public Monster Clone()
        {
            return (Monster)MemberwiseClone();
        }
    }
    internal class Program
    {
        static void Main(string[] args)
        {
            Monster m1 = new Monster(10, 5, 100, "火球");
        }
    }
}
