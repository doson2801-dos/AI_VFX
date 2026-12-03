using UnityEngine;
using UnityEngine.UI;

namespace SlotFive
{
    /// <summary>Frame-by-frame sprite animation on the player fighter (trial: kimono swordsman B).
    /// If playerSpriteAnim is not set in the scene, Resources/SlotFive/PlayerSpriteAnim is used when it exists;
    /// delete that asset (or set the field to an empty set) to go back to the still hero art.</summary>
    public sealed partial class SlotFiveGame
    {
        [Header("Sprite animation (trial)")]
        [Tooltip("Frame-by-frame clips for the player fighter (idle / attack / skill / hit / die ...). " +
                 "Empty: Resources/SlotFive/PlayerSpriteAnim if present.")]
        public SpriteAnimSet playerSpriteAnim;
        [Tooltip("Casts of this tier or higher play the skill clip instead of attack.")]
        [Min(1)] public int skillAnimMinTier = 2;

        private SpriteSheetAnimator _playerAnim;
        private bool _wasEnded;

        private void AttachSpriteAnims()
        {
            if (!Application.isPlaying) return;            // never baked into the scene by Build Scene
            var set = playerSpriteAnim != null ? playerSpriteAnim : Resources.Load<SpriteAnimSet>("SlotFive/PlayerSpriteAnim");
            var fighter = _fighters[(int)Side.Player];
            if (set == null || fighter == null || set.clips.Count == 0) return;
            var old = fighter.transform.Find("SpriteAnim");
            var img = old != null ? old.GetComponent<Image>() : SlotFiveUi.Node("SpriteAnim", fighter.transform).gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            img.preserveAspect = false;
            var rt = img.rectTransform;
            // the frame's origin (feet) sits on the bottom centre of the fighter box; standing height fills the box
            float h = fighter.rectTransform.rect.height;
            float size = set.frameSize * h / Mathf.Max(1, set.standHeightPx);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(set.originPx.x / set.frameSize, 1f - set.originPx.y / set.frameSize);
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = Vector2.zero;
            _playerAnim = img.GetComponent<SpriteSheetAnimator>() ?? img.gameObject.AddComponent<SpriteSheetAnimator>();
            _playerAnim.set = set;
            _playerAnim.target = img;
            _playerAnim.ResetTo(set.defaultClip);
            fighter.enabled = false;                       // the still art is replaced; its colour (hit flash) is mirrored
        }

        private void PlayerAnimOnLaunch(Cast c)
        {
            if (_playerAnim == null || c.Kind != Kind.Damage || c.Target != Side.Foe) return;
            _playerAnim.Play(c.Tier >= skillAnimMinTier ? "skill" : "attack");
        }

        private void PlayerAnimOnImpact(Cast c)
        {
            if (_playerAnim == null || c.Kind != Kind.Damage || c.Target != Side.Player || c.Dodged) return;
            _playerAnim.Play("hit");
        }

        private void TickSpriteAnims()
        {
            if (_playerAnim == null) return;
            bool ended = Match.Phase == Phase.Ended;
            if (_wasEnded && !ended) _playerAnim.ResetTo(_playerAnim.set.defaultClip);   // new match
            _wasEnded = ended;
            if (ended && Match.DisplayHp(Side.Player) == 0) _playerAnim.Play("die");
            _playerAnim.Tick(_dtMs);
            var fc = _fighters[(int)Side.Player].color;     // hit flash tint; no grey-out (the die clip shows the defeat)
            _playerAnim.target.color = _playerAnim.Current == "die" ? Color.white : new Color(fc.r, fc.g, fc.b, 1f);
        }
    }
}
