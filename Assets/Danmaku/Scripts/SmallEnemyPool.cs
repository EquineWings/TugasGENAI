using System.Collections.Generic;
using UnityEngine;

namespace CrownOfFeathers.Danmaku
{
    public sealed class SmallEnemyPool : MonoBehaviour
    {
        [SerializeField] private SmallEnemy featherWispPrefab;
        [SerializeField] private SmallEnemy crownSentinelPrefab;
        [SerializeField] private SmallEnemy royalFeatherPrefab;
        [SerializeField] private SmallEnemy featherSpritePrefab;
        [SerializeField] private BulletEmitter emitter;
        [SerializeField] private PlayerSkills skills;
        [SerializeField] private GameManager game;
        [SerializeField] private Transform player;

        private readonly List<SmallEnemy> active = new List<SmallEnemy>(32);
        private SmallEnemy[] prefabs;
        private Stack<SmallEnemy>[] available;

        public int ActiveCount => active.Count;
        internal event System.Action<SmallEnemy.Kind, Vector2> EnemyDefeated;

        private void Awake()
        {
            prefabs = new[] { featherWispPrefab, crownSentinelPrefab, royalFeatherPrefab, featherSpritePrefab };
            available = new Stack<SmallEnemy>[prefabs.Length];
            for (int kind = 0; kind < prefabs.Length; kind++)
            {
                if (prefabs[kind] == null)
                    continue;
                int capacity = kind == (int)SmallEnemy.Kind.FeatherSprite ? 24 : 8;
                available[kind] = new Stack<SmallEnemy>(capacity);
                for (int i = 0; i < capacity; i++)
                    available[kind].Push(Create(kind));
            }
        }

        private SmallEnemy Create(int kind)
        {
            SmallEnemy enemy = Instantiate(prefabs[kind], transform);
            enemy.gameObject.SetActive(false);
            return enemy;
        }

        internal void Spawn(SmallEnemy.Kind kind, Vector2 position, int wave, bool shoots, float speed,
            SmallEnemy.FlightPath? path)
        {
            int index = (int)kind;
            Stack<SmallEnemy> bucket = available[index];
            if (bucket == null)
                return;
            SmallEnemy enemy = bucket.Count > 0 ? bucket.Pop() : Create(index);
            enemy.Launch(position, wave, shoots, speed, path);
            active.Add(enemy);
        }

        private void Update()
        {
            if (!game.IsPlaying)
            {
                RetireAll();
                return;
            }
            if (!game.CombatActive || skills.EnemyDeltaTime <= 0f)
                return;

            bool allowFire = skills.NovaFrame != Time.frameCount;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                SmallEnemy enemy = active[i];
                enemy.Advance(skills.EnemyDeltaTime, allowFire, player.position, emitter);
                if (enemy.Escaped)
                    ReturnAt(i);
            }
        }

        internal bool HasEnemiesFrom(int wave)
        {
            foreach (SmallEnemy enemy in active)
                if (enemy.Wave == wave)
                    return true;
            return false;
        }

        internal bool CheckShot(Bullet bullet, Vector2 previous)
        {
            for (int i = 0; i < active.Count; i++)
            {
                SmallEnemy enemy = active[i];
                if (!enemy.CheckShot(bullet, previous))
                    continue;
                if (enemy.Defeated)
                    RemoveDefeatedAt(i);
                return true;
            }
            return false;
        }

        internal void DamageAll(float amount)
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                SmallEnemy enemy = active[i];
                enemy.TakeDamage(amount);
                if (enemy.Defeated)
                    RemoveDefeatedAt(i);
            }
        }

        internal void RetireAll()
        {
            for (int i = active.Count - 1; i >= 0; i--)
                ReturnAt(i);
        }

        private void RemoveDefeatedAt(int index)
        {
            SmallEnemy.Kind kind = active[index].EnemyKind;
            Vector2 position = active[index].transform.position;
            ReturnAt(index);
            game.Score.EnemyDefeated(kind);
            EnemyDefeated?.Invoke(kind, position);
        }

        private void ReturnAt(int index)
        {
            SmallEnemy enemy = active[index];
            enemy.gameObject.SetActive(false);
            available[(int)enemy.EnemyKind].Push(enemy);
            int last = active.Count - 1;
            active[index] = active[last];
            active.RemoveAt(last);
        }
    }
}
