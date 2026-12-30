using System.Security;

namespace Lesson20_特性类库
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
        public string name;
        [MyCustom()]
        public int hp;
        public int atk;
        public int def;
        public Position pos;
    }
}

