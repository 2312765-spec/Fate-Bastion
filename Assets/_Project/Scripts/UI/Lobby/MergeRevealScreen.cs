using System;
using System.Collections.Generic;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using FateBastion.Core;
using FateBastion.Meta;

namespace FateBastion.UI
{
    /// <summary>
    /// Merge reveal overlay (Screen_Collection/MergeRevealPanel, C-12): the three spare cards appear, gather and fuse in
    /// a flash of the new rarity's colour, then the new hero flips in over turning light rays, with the gacha reveal
    /// sound of its rarity. Higher rarities punch harder (<see cref="MergeRevealTiming"/>). A click on the stage skips to
    /// the end; "Tiếp tục" or Esc closes. Unscaled-time tweens.
    /// </summary>
    public sealed class MergeRevealScreen : LobbyScreen
    {
        public const string PanelPath = "Panel";
        public const string StagePath = PanelPath + "/Stage";
        public const string SourceCardPrefix = "SourceCard_";
        public const int SourceCount = 3;

        private readonly List<HeroCardView> _sources = new List<HeroCardView>(SourceCount);
        private readonly List<Vector2> _sourceRest = new List<Vector2>(SourceCount);
        private HeroCardView _resultCard;
        private Image _rays;
        private Image _flash;
        private TMP_Text _resultText;
        private CanvasGroup _resultTextGroup;
        private string _heroId;
        private Rarity _rarity;
        private bool _revealed;
        private bool _shown;

        public override string Title => "Ghép tướng";

        /// <summary>Raised when the overlay closes after a reveal, with the new hero's id.</summary>
        public event Action<string> Finished;

        /// <summary>True once the new hero is shown (after the flash, or at once after a skip).</summary>
        public bool IsRevealed => _revealed;

        protected override void OnBind()
        {
            for (int i = 0; i < SourceCount; i++)
            {
                Transform node = UiFind.Node(transform, $"{StagePath}/{SourceCardPrefix}{i + 1}", this);
                if (node == null) continue;
                var card = new HeroCardView(node);
                _sources.Add(card);
                _sourceRest.Add(card.Root.anchoredPosition);
            }

            Transform result = UiFind.Node(transform, StagePath + "/ResultCard", this);
            if (result != null) _resultCard = new HeroCardView(result);
            _rays = UiFind.Optional<Image>(transform, StagePath + "/Rays");
            _flash = UiFind.Optional<Image>(transform, StagePath + "/Flash");
            _resultText = UiFind.Optional<TMP_Text>(transform, PanelPath + "/ResultText");
            if (_resultText != null)
            {
                _resultTextGroup = _resultText.GetComponent<CanvasGroup>();
                if (_resultTextGroup == null) _resultTextGroup = _resultText.gameObject.AddComponent<CanvasGroup>();
            }

            Button skip = UiFind.Optional<Button>(transform, StagePath + "/SkipArea");
            if (skip != null) skip.onClick.AddListener(Skip);
            Button next = UiFind.Get<Button>(transform, PanelPath + "/Buttons/ContinueButton", this);
            if (next != null) next.onClick.AddListener(Close);
        }

        /// <summary>Opens the overlay for a successful merge of <paramref name="spent"/> (the spare copies used).</summary>
        public void Show(MergeResult result, Rarity spentRarity, IReadOnlyList<string> spent)
        {
            if (!result.Success) return;

            _heroId = result.HeroId;
            _rarity = result.Rarity;
            _revealed = false;
            _shown = true;
            Context.Open(this);

            var timing = new MergeRevealTiming(result.Rarity);
            StopTweens();
            SetupSources(spentRarity, spent);
            SetupResult(result);
            Play(timing);
        }

        /// <summary>Jumps to the final state: no cards left, new hero shown, sound played once.</summary>
        public void Skip()
        {
            if (!_shown || _revealed) return;
            StopTweens();
            foreach (HeroCardView card in _sources) card.Root.gameObject.SetActive(false);
            if (_flash != null) SetAlpha(_flash, 0f);
            Reveal(new MergeRevealTiming(_rarity), animate: false);
        }

        protected override void Refresh()
        {
        }

        protected override void OnClosed()
        {
            base.OnClosed();
            StopTweens();
            if (!_shown) return;

            _shown = false;
            string heroId = _heroId;
            _heroId = null;
            Finished?.Invoke(heroId);
        }

        private void SetupSources(Rarity spentRarity, IReadOnlyList<string> spent)
        {
            for (int i = 0; i < _sources.Count; i++)
            {
                HeroCardView card = _sources[i];
                string id = spent != null && i < spent.Count ? spent[i] : null;
                if (id == null)
                {
                    card.Hide();
                    continue;
                }

                card.Set(id, Context.HeroData(id), spentRarity, -1, false, false, false);
                card.Root.anchoredPosition = _sourceRest[i];
                card.Root.localScale = Vector3.one * 0.6f;
                card.Root.localRotation = Quaternion.identity;
                SetGroupAlpha(card.Root, 0f);
            }
        }

        private void SetupResult(MergeResult result)
        {
            Color color = UiText.RarityColor(result.Rarity);
            if (_resultCard != null)
            {
                _resultCard.Set(result.HeroId, Context.HeroData(result.HeroId), result.Rarity, -1, false, result.IsNew, false);
                _resultCard.Root.gameObject.SetActive(false);
            }

            if (_rays != null)
            {
                _rays.color = new Color(color.r, color.g, color.b, 0f);
                _rays.rectTransform.localRotation = Quaternion.identity;
            }

            if (_flash != null)
            {
                _flash.color = new Color(Mathf.Lerp(color.r, 1f, 0.5f), Mathf.Lerp(color.g, 1f, 0.5f), Mathf.Lerp(color.b, 1f, 0.5f), 0f);
                _flash.rectTransform.localScale = Vector3.one * 0.3f;
            }

            if (_resultText != null)
            {
                string bonus = result.GemsAwarded > 0 ? $"  ·  Tướng mới +{UiText.Gems(result.GemsAwarded)}" : string.Empty;
                _resultText.text = $"Bạn nhận được {Context.HeroName(result.HeroId)} ({UiText.RarityName(result.Rarity)}){bonus}";
                _resultTextGroup.alpha = 0f;
            }
        }

        private void Play(MergeRevealTiming timing)
        {
            LobbySounds.Merge();
            for (int i = 0; i < _sources.Count; i++)
            {
                HeroCardView card = _sources[i];
                if (!card.Root.gameObject.activeSelf) continue;

                RectTransform rect = card.Root;
                float delay = MergeRevealTiming.SourceDelay(i);
                CanvasGroup group = rect.GetComponent<CanvasGroup>();
                Tween.Alpha(group, 1f, MergeRevealTiming.SourceAppear * 0.6f, Ease.OutQuad, startDelay: delay, useUnscaledTime: true);
                Tween.Scale(rect, 1f, MergeRevealTiming.SourceAppear, Ease.OutBack, startDelay: delay, useUnscaledTime: true);

                // Gather: slide to the centre and shrink, then vanish into the flash.
                Tween.UIAnchoredPosition(rect, Vector2.zero, MergeRevealTiming.GatherDuration, Ease.InBack,
                    startDelay: MergeRevealTiming.GatherStart, useUnscaledTime: true);
                Tween.Scale(rect, 0.75f, MergeRevealTiming.GatherDuration, Ease.InQuad,
                    startDelay: MergeRevealTiming.GatherStart, useUnscaledTime: true);
                Tween.Scale(rect, 0.2f, MergeRevealTiming.FuseDuration, Ease.InQuad, startDelay: timing.Fuse, useUnscaledTime: true);
                Tween.Alpha(group, 0f, MergeRevealTiming.FuseDuration, Ease.InQuad, startDelay: timing.Fuse, useUnscaledTime: true);
            }

            if (_flash != null)
            {
                Tween.Alpha(_flash, 1f, MergeRevealTiming.FuseDuration, Ease.OutQuad, startDelay: timing.Fuse, useUnscaledTime: true);
                Tween.Scale(_flash.rectTransform, timing.FlashScale, MergeRevealTiming.FuseDuration + MergeRevealTiming.FlashOut,
                    Ease.OutCubic, startDelay: timing.Fuse, useUnscaledTime: true);
                Tween.Alpha(_flash, 0f, MergeRevealTiming.FlashOut, Ease.InQuad,
                    startDelay: timing.Fuse + MergeRevealTiming.FuseDuration, useUnscaledTime: true);
            }

            Tween.Delay(this, timing.Reveal, () => Reveal(timing, animate: true), useUnscaledTime: true);
        }

        private void Reveal(MergeRevealTiming timing, bool animate)
        {
            if (_revealed) return;
            _revealed = true;
            AudioReveal();

            if (_resultCard != null)
            {
                RectTransform rect = _resultCard.Root;
                rect.gameObject.SetActive(true);
                if (animate)
                {
                    rect.localScale = Vector3.one * 0.6f;
                    rect.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    SetGroupAlpha(rect, 0f);
                    Tween.Alpha(rect.GetComponent<CanvasGroup>(), 1f, MergeRevealTiming.FlipDuration * 0.6f, Ease.OutQuad, useUnscaledTime: true);
                    Tween.Scale(rect, 1f, MergeRevealTiming.FlipDuration, Ease.OutBack, useUnscaledTime: true);
                    Tween.LocalRotation(rect, Quaternion.identity, MergeRevealTiming.FlipDuration, Ease.OutCubic, useUnscaledTime: true);
                    if (timing.PunchStrength > 0f)
                    {
                        float punch = timing.PunchStrength;
                        Tween.PunchScale(rect, new Vector3(punch, punch, 0f), 0.5f, frequency: 7f,
                            startDelay: MergeRevealTiming.FlipDuration, useUnscaledTime: true);
                    }
                }
                else
                {
                    rect.localScale = Vector3.one;
                    rect.localRotation = Quaternion.identity;
                    SetGroupAlpha(rect, 1f);
                }
            }

            if (_rays != null)
            {
                float fade = animate ? MergeRevealTiming.FlipDuration : 0f;
                if (fade > 0f) Tween.Alpha(_rays, timing.RaysAlpha, fade, Ease.OutQuad, useUnscaledTime: true);
                else SetAlpha(_rays, timing.RaysAlpha);
                Tween.LocalEulerAngles(_rays.rectTransform, Vector3.zero, new Vector3(0f, 0f, -360f), timing.RaysTurnSeconds,
                    Ease.Linear, cycles: -1, useUnscaledTime: true);
            }

            if (_resultTextGroup != null)
            {
                if (animate) Tween.Alpha(_resultTextGroup, 1f, MergeRevealTiming.FlipDuration, Ease.OutQuad,
                    startDelay: MergeRevealTiming.FlipDuration * 0.5f, useUnscaledTime: true);
                else _resultTextGroup.alpha = 1f;
            }
        }

        private void AudioReveal() => LobbySounds.MergeReveal(_rarity);

        private void StopTweens()
        {
            Tween.StopAll(this);
            foreach (HeroCardView card in _sources) StopCard(card);
            if (_resultCard != null) StopCard(_resultCard);
            if (_rays != null)
            {
                Tween.StopAll(_rays);
                Tween.StopAll(_rays.rectTransform);
            }

            if (_flash != null)
            {
                Tween.StopAll(_flash);
                Tween.StopAll(_flash.rectTransform);
            }

            if (_resultTextGroup != null) Tween.StopAll(_resultTextGroup);
        }

        private static void StopCard(HeroCardView card)
        {
            Tween.StopAll(card.Root);
            CanvasGroup group = card.Root.GetComponent<CanvasGroup>();
            if (group != null) Tween.StopAll(group);
        }

        private static void SetGroupAlpha(RectTransform rect, float alpha)
        {
            CanvasGroup group = rect.GetComponent<CanvasGroup>();
            if (group != null) group.alpha = alpha;
        }

        private static void SetAlpha(Graphic graphic, float alpha)
        {
            Color color = graphic.color;
            color.a = alpha;
            graphic.color = color;
        }
    }
}
