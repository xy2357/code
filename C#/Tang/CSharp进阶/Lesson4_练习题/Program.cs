using System.Collections;

namespace Lesson4_练习题
{
    internal class Program
    {
        static void Main(string[] args)
        {
            MonsterMgr.Instance.AddMonster();
            MonsterMgr.Instance.AddMonster();
            MonsterMgr.Instance.AddMonster();
            MonsterMgr.Instance.AddMonster();
            MonsterMgr.Instance.AddMonster();
            MonsterMgr.Instance.RemoveMonster(0);
            MonsterMgr.Instance.RemoveMonster(3);
        }
    }

    class MonsterMgr
    {
        private MonsterMgr() { }

        private static MonsterMgr instance = new MonsterMgr();

        private Hashtable monsterTable = new Hashtable();

        public static MonsterMgr Instance
        {
            get
            {
                return instance;
            }
        }

        private int monsterID = 0;

        public void AddMonster()
        {
            Monster monster = new Monster(monsterID);
            Console.WriteLine($"创建了{monster.id}的怪物");
            monsterTable.Add(monster.id, monster);
            ++monsterID;
        }
        public void RemoveMonster(int monsterID)
        {
            if (monsterTable.ContainsKey(monsterID))
            {
                (monsterTable[monsterID] as Monster).Dead();
                monsterTable.Remove(monsterID);
                Console.WriteLine($"删除了{monsterID}的怪物");
            }
        }
    }

    class Monster
    {
        public int id;

        public Monster(int id)
        {
            this.id = id;
        }

        public void Dead()
        {

        }
    }
}
