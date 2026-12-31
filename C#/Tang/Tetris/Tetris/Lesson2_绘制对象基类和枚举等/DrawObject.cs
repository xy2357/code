using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Tetris.Lesson2_绘制对象基类和枚举等
{
    enum E_DrawType
    {
        Wall,
        Cube,
        Line,
        Tank,
        Left_Ladder,
        Right_Ladder,
        Left_Long_Ladder,
        Right_Long_Laddder,

    }

    internal class DrawObject : IDraw
    {
        public Position pos;
        public E_DrawType type;

        public DrawObject(E_DrawType type)
        {
            this.type = type;
        }

        public DrawObject(E_DrawType type,int x,int y):this(type)
        {
            this.pos = new Position(x, y);
        }

        public void Draw()
        {
            Console.SetCursorPosition(pos.x, pos.y);
            switch (type)
            {
                case E_DrawType.Wall:
                    Console.ForegroundColor = ConsoleColor.Red;
                    break;
                case E_DrawType.Cube:
                    Console.ForegroundColor = ConsoleColor.Blue;
                    break;
                case E_DrawType.Line:
                    Console.ForegroundColor = ConsoleColor.Green;
                    break;
                case E_DrawType.Tank:
                    Console.ForegroundColor = ConsoleColor.Cyan;
                    break;
                case E_DrawType.Left_Ladder:
                case E_DrawType.Right_Ladder:
                    Console.ForegroundColor = ConsoleColor.Magenta;
                    break;
                case E_DrawType.Left_Long_Ladder:
                case E_DrawType.Right_Long_Laddder:
                    Console.ForegroundColor = ConsoleColor.DarkGray;
                    break;
            }
            Console.Write("■");
        }
        

        //切换方块类型，主要用于方块下落到最下面时时变成墙壁
        public void ChangeType(E_DrawType type)
        {
            this.type = type;
        }
    }
}
