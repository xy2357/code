using System.Security;

namespace Lesson19_反射类库
{
    public struct Position
    {
        public int posX;
        public int posY;
    }

    public class MyCustomAttribute : Attribute
    {

    }

    public class Player
    {
        public string Name { get; set; }
        [MyCustom()]
        public int Hp { get; set; }
        public int Atk { get; set; }
        public int Def { get; set; }
        public Position Pos { get; set; }

        public Player(string name,int hp,Position pos)
        {
            Name = name;
            Hp = hp;
            Pos = pos;
        }
    }
}
