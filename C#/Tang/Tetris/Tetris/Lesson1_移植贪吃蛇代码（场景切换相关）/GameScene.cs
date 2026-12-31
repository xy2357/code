using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Tetris.Lesson3_地图相关;

namespace Tetris.Lesson1_移植贪吃蛇代码_场景切换相关_
{
    internal class GameScene : ISceneUpdate
    {

        Map map;

        public GameScene()
        {
            map = new Map();
        }
        public void update()
        {
            map.Draw(); 
        }
    }
}
