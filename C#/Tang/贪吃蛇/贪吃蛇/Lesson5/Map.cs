using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using 贪吃蛇.Lesson1;
using 贪吃蛇.Lesson3;
using 贪吃蛇.Lesson4;

namespace 贪吃蛇.Lesson5
{
    internal class Map : IDraw
    {
        private Wall[] walls;

        public Map()
        {
            walls = new Wall[Game.w + (Game.h - 3) * 2];
            for (int i = 0; i < Game.h; i+=2)
            {
                walls[i] = new Wall(i, 0);
            }
        }

        public void Draw()
        {
            throw new NotImplementedException();
        }
    }
}
