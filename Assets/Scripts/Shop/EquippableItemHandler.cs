using UnityEngine;

namespace OceanEscape
{
    public sealed class EquippableItemHandler : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer character;
        [SerializeField] private SpriteRenderer heldWeapon;
        [SerializeField] private Sprite idle;
        [SerializeField] private Sprite[] runFrames;
        [SerializeField] private Vector2 idleHand = new Vector2(0.65f, 0.43f);
        [SerializeField] private Vector2[] runHands;

        private void LateUpdate()
        {
            ShopItem weapon = PlayerProgression.Current.Weapon;
            heldWeapon.sprite = weapon == null ? null : weapon.icon;
            heldWeapon.enabled = heldWeapon.sprite != null && character.enabled && character.sprite != null;
            if (!heldWeapon.enabled)
                return;

            int frame = System.Array.IndexOf(runFrames, character.sprite);
            bool movingPose = character.sprite != idle && frame >= 0 && frame < runHands.Length;
            Vector2 hand = movingPose ? runHands[frame] : idleHand;
            Bounds body = character.sprite.bounds;
            Bounds art = heldWeapon.sprite.bounds;

            float size = body.size.y * weapon.HeldSize;
            float scale = size / Mathf.Max(art.size.x, art.size.y);
            float facing = character.flipX ? -1f : 1f;
            Vector3 grip = art.min + Vector3.Scale(art.size, weapon.WeaponGrip);
            Vector3 handPosition = body.min + Vector3.Scale(body.size, hand);
            heldWeapon.transform.localScale = Vector3.one * scale;
            heldWeapon.transform.localPosition = new Vector3(
                facing * (handPosition.x - grip.x * scale),
                handPosition.y - grip.y * scale, 0f);
            heldWeapon.flipX = character.flipX;
        }
    }
}
