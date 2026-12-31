using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Tetris.Lesson1_移植贪吃蛇代码_场景切换相关_;
using Tetris.Lesson2_绘制对象基类和枚举等;

namespace Tetris.Lesson3_地图相关
{
    internal class Map : IDraw
    {
        //固定墙壁
        private List<DrawObject> walls = new List<DrawObject>();
        //动态墙壁
        private List<DrawObject> dynamicWalls = new List<DrawObject>();

        public Map()
        {
            for (int i = 0; i < Game.w; i += 2)
            {
                walls.Add(new DrawObject(E_DrawType.Wall, i, Game.h - 6));
            }

            for (int i = 0; i < Game.h - 6; i++)
            {
                walls.Add(new DrawObject(E_DrawType.Wall, 0, i));
            }

            for (int i = 0; i < Game.h - 6; i++)
            {
                walls.Add(new DrawObject(E_DrawType.Wall, Game.w - 2, i));
            }
        }

        public void Draw()
        {

            //绘制固定墙壁
            for (int i = 0; i < walls.Count; i++)
            {
                walls[i].Draw();
            }
            //绘制动态墙壁
            for (int i = 0; i < dynamicWalls.Count; i++)
            {
                walls[i].Draw();
            }
        }

        public void AddWalls(List<DrawObject> walls)
        {
            for (int i = 0; i < walls.Count; i++)
            {
                walls[i].ChangeType(E_DrawType.Wall);
                dynamicWalls.Add(walls[i]);
            }
        }
    }
}
