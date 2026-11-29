using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using 贪吃蛇.Lesson1;
using 贪吃蛇.Lesson3;
using 贪吃蛇.Lesson6;

namespace 贪吃蛇.Lesson4
{
    internal class Food : GameObject
    {
        public Food(Snake snake)
        {
            RandomPos(snake);
        }

        public override void Draw()
        {
            Console.SetCursorPosition(pos.x, pos.y);
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.Write("◎");
        }

        //随机位置和蛇的位置有关系，有了蛇再来考虑
        public void RandomPos(Snake snake)
        {
            //随机位置
            Random r = new Random();
            int x = r.Next(2, (Game.w - 2) / 2) * 2;
            int y = r.Next(1, Game.h - 4);
            pos = new Position(x, y);
            //判断食物的位置是否和蛇重合
            //如果重合，就会重新随机位置
            if (snake.CheckSamePos(pos))
            {
                RandomPos(snake);
            }
            ;
        }
    }
}
