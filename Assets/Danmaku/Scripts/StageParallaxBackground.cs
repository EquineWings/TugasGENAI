using System;
using UnityEngine;

namespace CrownOfFeathers.Danmaku
{
    [DisallowMultipleComponent]
    public sealed class StageParallaxBackground : MonoBehaviour
    {
        [Serializable]
        private sealed class Layer
        {
            [SerializeField] internal Sprite tile;
            [SerializeField, Min(0f)] internal float fallSpeed;
            [SerializeField, Min(0f)] internal float drift;
            [Tooltip("World-space repeat height. Zero preserves the tile's aspect ratio.")]
            [SerializeField, Min(0f)] internal float loopHeight;
            [SerializeField] internal int sortingOrder = -15;
            [SerializeField] internal Sprite ornament;
            [SerializeField] internal Vector2 ornamentOffset;
            [SerializeField, Min(.1f)] internal float ornamentSize = 2f;
            [SerializeField] internal float degreesPerSecond;
            [Tooltip("Opacity in the opening, middle and approach to the main boss.")]
            [SerializeField] internal Vector3 journeyOpacity = Vector3.one;
            [Tooltip("Recurring environmental event: period, duration and starting offset in seconds.")]
            [SerializeField] internal Vector3 eventTiming;
            [SerializeField, Range(0f, 1f)] internal float eventOpacity;

            [NonSerialized] internal Transform[] tiles;
            [NonSerialized] internal Transform[] ornaments;
            [NonSerialized] internal SpriteRenderer[] renderers;
            [NonSerialized] internal Color previousTint;
            [NonSerialized] internal float height, offset, driftPhase, angle;
        }

        [SerializeField] private Material spriteMaterial;
        [SerializeField] private Layer[] layers = Array.Empty<Layer>();
        [SerializeField] private GameManager game;
        [SerializeField] private DialoguePresenter dialogue;
        [SerializeField] private StageOneWaves stageOne;
        [SerializeField] private SangkaraBossController hime;
        [SerializeField] private StageTwoWaves stageTwo;
        [SerializeField] private MinaEncounter mina;
        [SerializeField] private Color encounterTint = new Color(.74f, .82f, .94f);

        private const float Overscan = .18f;
        private const float PulseDuration = .85f;
        private float journey, focus, pulseRemaining;
        private double visualSeconds;
        private bool stageTwoApproach, wasInEncounter, wasShowingIntro;

        private void Awake()
        {
            foreach (var layer in layers)
            {
                if (layer.tile == null) continue;
                Vector2 size = layer.tile.bounds.size;
                float width = (GameManager.HalfWidth + layer.drift + Overscan) * 2f;
                layer.height = layer.loopHeight > 0f ? layer.loopHeight : width * size.y / size.x;
                int rows = Mathf.CeilToInt(GameManager.HalfHeight * 2f / layer.height) + 2;
                layer.tiles = new Transform[rows];
                if (layer.ornament != null)
                    layer.ornaments = new Transform[rows];
                layer.renderers = new SpriteRenderer[rows * (layer.ornament != null ? 2 : 1)];

                for (int i = 0; i < rows; i++)
                {
                    var row = new GameObject(layer.tile.name + " Row").transform;
                    row.SetParent(transform, false);
                    layer.tiles[i] = row;
                    var tile = AddSprite(row, layer.tile, layer.sortingOrder);
                    tile.transform.localScale = new Vector3(width / size.x, layer.height / size.y, 1f);
                    layer.renderers[i] = tile;
                    if (layer.ornaments == null) continue;
                    var ornament = AddSprite(row, layer.ornament, layer.sortingOrder + 1);
                    ornament.transform.localPosition = layer.ornamentOffset;
                    ornament.transform.localScale = Vector3.one * (layer.ornamentSize / layer.ornament.bounds.size.x);
                    layer.ornaments[i] = ornament.transform;
                    layer.renderers[rows + i] = ornament;
                }
            }
            Advance(0f);
        }

        private void OnEnable()
        {
            if (stageTwo == null) return;
            stageTwo.Finished += OnStageTwoWaveFinished;
            stageTwo.Started += OnStageTwoWaveStarted;
        }

        private void OnDisable()
        {
            if (stageTwo == null) return;
            stageTwo.Finished -= OnStageTwoWaveFinished;
            stageTwo.Started -= OnStageTwoWaveStarted;
        }

        // Only the scene that owns this scheduler sends these zero-based wave indices.
        private void OnStageTwoWaveFinished(int wave)
        {
            if (wave == 3 || wave == StageTwoWaves.WaveCount - 1)
                stageTwoApproach = true;
        }

        private void OnStageTwoWaveStarted(int wave, string name) => stageTwoApproach = false;

        private SpriteRenderer AddSprite(Transform row, Sprite sprite, int order)
        {
            var renderer = new GameObject(sprite.name, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            renderer.transform.SetParent(row, false);
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            if (spriteMaterial != null)
                renderer.sharedMaterial = spriteMaterial;
            return renderer;
        }

        private void LateUpdate()
        {
            if (game == null || !game.PauseBlockedThisFrame)
                Advance(Time.unscaledDeltaTime);
        }

        private void Advance(float delta)
        {
            visualSeconds += delta;
            var midboss = stageOne != null ? stageOne.CurrentMidboss : null;
            bool visitingMidboss = midboss != null && !midboss.IsFinished;
            int wave = stageTwo != null ? stageTwo.WaveNumber : stageOne != null ? stageOne.WaveNumber : 1;
            if (visitingMidboss) wave--;
            journey = Mathf.MoveTowards(journey, Mathf.InverseLerp(2f, 7f, wave), delta * .26f);

            bool playing = game == null || game.IsPlaying;
            bool inEncounter = playing && ((visitingMidboss && midboss.isActiveAndEnabled) ||
                (hime != null && hime.isActiveAndEnabled) || (mina != null && mina.isActiveAndEnabled));
            if (inEncounter || !playing) stageTwoApproach = false;
            bool intro = playing && !inEncounter && (visitingMidboss || stageTwoApproach ||
                (dialogue != null && dialogue.IsShowingBossIntro));
            if ((intro && !wasShowingIntro) || (inEncounter && !wasInEncounter))
                pulseRemaining = PulseDuration;
            if (!playing) pulseRemaining = 0f;
            wasShowingIntro = intro;
            wasInEncounter = inEncounter;

            float targetFocus = intro ? .82f : inEncounter ? .42f : 0f;
            focus = Mathf.MoveTowards(focus, targetFocus, delta * (targetFocus > focus ? 1.8f : .72f));
            pulseRemaining = Mathf.Max(0f, pulseRemaining - delta);
            float pulse = Mathf.Sin(Mathf.PI * (pulseRemaining / PulseDuration));
            float emphasis = Mathf.Clamp01(focus + pulse * .14f);
            Color tint = Color.Lerp(Color.white, encounterTint, emphasis);
            float motionDelta = delta * Mathf.Lerp(1f, .54f, emphasis);

            foreach (var layer in layers)
            {
                if (layer.tiles == null) continue;
                layer.offset = Mathf.Repeat(layer.offset + layer.fallSpeed * motionDelta, layer.height);
                layer.driftPhase = Mathf.Repeat(layer.driftPhase + motionDelta * .19f, Mathf.PI * 2f);
                float x = layer.drift * Mathf.Sin(layer.driftPhase);
                float bottom = -GameManager.HalfHeight - layer.offset - layer.height;
                layer.angle = Mathf.Repeat(layer.angle + layer.degreesPerSecond * motionDelta, 360f);
                float opacity = journey < .5f
                    ? Mathf.Lerp(layer.journeyOpacity.x, layer.journeyOpacity.y, journey * 2f)
                    : Mathf.Lerp(layer.journeyOpacity.y, layer.journeyOpacity.z, (journey - .5f) * 2f);
                Vector3 timing = layer.eventTiming;
                if (timing.x > 0f && timing.y > 0f)
                {
                    float time = (float)((visualSeconds + timing.z) % timing.x);
                    float envelope = time < timing.y ? Mathf.Sin(Mathf.PI * time / timing.y) : 0f;
                    opacity += envelope * layer.eventOpacity * Mathf.Lerp(1f, .25f, emphasis);
                }
                // Near snow and sparks have the sharpest silhouettes. Give the bullets that contrast during boss sections.
                if (layer.sortingOrder >= -14)
                    opacity *= Mathf.Lerp(1f, .42f, emphasis);
                Color layerTint = new Color(tint.r, tint.g, tint.b, Mathf.Clamp01(opacity));
                if (layerTint != layer.previousTint)
                {
                    foreach (var renderer in layer.renderers)
                    {
                        renderer.color = layerTint;
                        renderer.enabled = layerTint.a > .001f;
                    }
                    layer.previousTint = layerTint;
                }
                for (int i = 0; i < layer.tiles.Length; i++)
                {
                    layer.tiles[i].localPosition = new Vector3(x, bottom + (i + .5f) * layer.height, 0f);
                    if (layer.ornaments != null)
                        layer.ornaments[i].localRotation = Quaternion.Euler(0f, 0f, layer.angle);
                }
            }
        }
    }
}
