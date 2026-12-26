using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastConvoy
{
    /// Assign a PNG and its matching JSON TextAsset. Use a separate visual child for this component.
    /// It does not move the Transform or apply damage.
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class ConvoyCelPlayer : MonoBehaviour
    {
        [SerializeField] Texture2D sheet;
        [SerializeField] TextAsset timing;
        [SerializeField] string initialClip = "walk";
        [SerializeField] bool faceLeft;
        [Min(0)] public float speed = 1f;
        public event Action Contact;
        public event Action Finished;

        [Serializable] sealed class Clip
        {
            public string name;
            public int row, count;
            public float duration, contact;
            public bool loop, flip;
            [NonSerialized] public Sprite[] frames;
        }

        [Serializable] sealed class Bank
        {
            public int columns, size, pivot;
            public float ppu;
            public Clip[] clips;
            [NonSerialized] public int users;
            [NonSerialized] public TextAsset source;

            public Clip Find(string name)
            {
                foreach (var item in clips)
                    if (item.name == name) return item;
                return null;
            }

            public bool Fits(Texture2D texture)
            {
                if (columns < 1 || size < 1 || ppu <= 0 || pivot < 0 || pivot >= size ||
                    texture.width != columns * size || clips == null || clips.Length == 0)
                    return false;
                int height = 0;
                foreach (var item in clips)
                {
                    if (item.count < 1 || item.duration <= 0 || item.row < 0) return false;
                    height = Mathf.Max(height, item.row + (item.count + columns - 1) / columns);
                }
                return texture.height == height * size;
            }

            public void Slice(Texture2D texture)
            {
                var origin = new Vector2(.5f, (float)pivot / size);
                foreach (var item in clips)
                {
                    item.frames = new Sprite[item.count];
                    for (int i = 0; i < item.count; i++)
                    {
                        int x = (i % columns) * size;
                        int y = texture.height - (item.row + i / columns + 1) * size;
                        item.frames[i] = Sprite.Create(texture, new Rect(x, y, size, size),
                            origin, ppu, 0, SpriteMeshType.FullRect);
                    }
                }
            }
        }

        // All actors using the same sheet share its sprite objects.
        static readonly Dictionary<Texture2D, Bank> banks = new Dictionary<Texture2D, Bank>();
        Bank bank;
        Texture2D bound;
        SpriteRenderer view;
        Clip current;
        float seconds;
        bool playing;

        void Awake()
        {
            view = GetComponent<SpriteRenderer>();
            if (!sheet || !timing)
            {
                Debug.LogError("Assign the motion PNG and its JSON timing file.", this);
                enabled = false;
                return;
            }
            if (!banks.TryGetValue(sheet, out var loaded))
            {
                loaded = JsonUtility.FromJson<Bank>(timing.text);
                if (loaded == null || !loaded.Fits(sheet))
                {
                    Debug.LogError("The sheet and timing do not match. Check maximum texture size and NPOT scaling.", this);
                    enabled = false;
                    return;
                }
                loaded.source = timing;
                loaded.Slice(sheet);
                banks.Add(sheet, loaded);
            }
            if (loaded.source != timing)
            {
                Debug.LogError("This motion sheet is bound to another timing file.", this);
                enabled = false;
                return;
            }
            bank = loaded;
            bound = sheet;
            bank.users++;
            Play(initialClip, faceLeft);
        }

        public bool Play(string clipName, bool left = false, bool restart = true)
        {
            if (bank == null) return false;
            // Foreman has separately lettered left-facing frames.
            var selected = left ? bank.Find(clipName + "Left") : null;
            if (selected == null) selected = bank.Find(clipName);
            if (selected == null) return false;
            view.flipX = left && !selected.flip;
            if (!restart && current == selected) return true;
            current = selected;
            seconds = 0f;
            playing = true;
            view.sprite = current.frames[0];
            return true;
        }

        void Update()
        {
            if (!playing || current == null || speed <= 0f) return;
            float before = seconds;
            seconds += Time.deltaTime * speed;
            bool touch = current.contact > 0 && before < current.contact && seconds >= current.contact;
            if (current.loop) seconds %= current.duration;
            bool done = !current.loop && seconds >= current.duration;
            int i = Mathf.Min(current.count - 1, Mathf.FloorToInt(seconds / current.duration * current.count));
            view.sprite = current.frames[i];
            if (done) playing = false;
            var active = current;
            if (touch) Contact?.Invoke();
            if (done && active == current && !playing) Finished?.Invoke();
        }

        void OnDestroy()
        {
            if (bank == null || --bank.users > 0) return;
            banks.Remove(bound);
            foreach (var clip in bank.clips)
                foreach (var sprite in clip.frames) Destroy(sprite);
        }
    }
}
