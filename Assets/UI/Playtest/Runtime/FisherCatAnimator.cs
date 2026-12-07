using UnityEngine;
using UnityEngine.UI;

namespace CatFishSlap.Phase5
{
    // Cutout animation is cosmetic: authoritative direction, HP and block state come from MatchFlowController.
    public sealed class FisherCatAnimator : MonoBehaviour
    {
        private RectTransform root, motion, body, head, leftArm, rightArm, leftLeg, rightLeg, tail, weapon, shield;
        private Image weaponImage, shieldImage, impactFlash;
        private readonly Image[] fragments = new Image[6];
        private readonly Image[] cracks = new Image[2];
        private readonly Image[] swordTrails = new Image[3];
        private Vector2 groundAnchor;
        private Vector2 bodyHome, headHome;
        private float poseStarted;
        private Pose pose;
        private int direction;
        // Whack swings one way, Sweep the other, Poke thrusts almost straight.
        private float Side => direction == 0 ? 1f : direction == 1 ? -1f : 0.3f;
        private bool mirror, attacker, shatterCounted;

        // Presentation polish state. Everything here is cosmetic and never read by gameplay code.
        private Image[] tintTargets = new Image[0];
        private Color[] tintOriginal = new Color[0];
        private bool tinted;
        private float phase;
        private bool reducedMotion;
        private float nextPrefAt;
        private Vector3 bodyScaleHome = Vector3.one;
        private bool haveApplied;
        private float blendStart, blendDuration;

        private struct Applied
        {
            public Vector2 root, motion, head;
            public float motionZ, headZ, leftArmZ, rightArmZ, tailZ, leftLegZ, rightLegZ, weaponZ;
        }
        private Applied lastApplied, blendFrom;

        // Dealer mode (the cat that shuffles and hands out the RPS cards) and first-person mode
        // (the local player's own cat is reduced to arms and equipment, so only the rival is seen).
        private bool dealer;
        private RectTransform heldDeck;
        private Image[] heldLayers;
        private bool firstPerson;
        private enum Pose { Idle, Attack, Block, Hit, Victory, Defeat, ResultVictory, ResultDefeat, Shuffle, Deal }
        public const float DisplayScale = 1.2f;
        public bool IsAttacker => attacker;
        public bool IsResultPose => pose == Pose.ResultVictory || pose == Pose.ResultDefeat;
        public int ShieldShatterCount { get; private set; }
        public bool ShieldRestored => shield != null && shield.gameObject.activeSelf;

        private void Awake()
        {
            root = (RectTransform)transform;
            motion = transform.Find("BodyMotion") as RectTransform;
            if (motion == null) { Debug.LogError("[CFS-CAT] BodyMotion missing"); return; }
            body = motion.Find("Body") as RectTransform;
            head = motion.Find("HeadPivot") as RectTransform;
            leftArm = motion.Find("LeftArmPivot") as RectTransform;
            rightArm = motion.Find("RightArmPivot") as RectTransform;
            leftLeg = motion.Find("LeftLegPivot") as RectTransform;
            rightLeg = motion.Find("RightLegPivot") as RectTransform;
            tail = motion.Find("TailPivot") as RectTransform;
            weapon = motion.Find("WeaponGrip") as RectTransform;
            shield = motion.Find("ShieldGrip") as RectTransform;
            weaponImage = weapon == null ? null : weapon.GetComponent<Image>();
            shieldImage = shield == null ? null : shield.GetComponent<Image>();
            bodyHome = body.anchoredPosition;
            headHome = head.anchoredPosition;
            groundAnchor = root.anchoredPosition;
            bodyScaleHome = body.localScale;
            phase = (GetInstanceID() & 255) * 0.0245f; // keeps two cats from bobbing in lockstep
            RefreshMotionPreference();
            CollectTintTargets();
            if (shieldImage != null) CreateShieldBreakEffect();
            if (weaponImage != null) CreateSwordTrails();
            SetRole(false);
            ApplyFirstPersonVisibility();
        }

        public void SetGroundAnchor(Vector2 anchor)
        {
            if (root == null) root = (RectTransform)transform;
            groundAnchor = anchor;
            root.anchoredPosition = anchor;
        }
        public void SetWeapon(Sprite sprite) { if (weaponImage != null && sprite != null) weaponImage.sprite = sprite; }
        public void SetFacing(bool faceLeft) { mirror = faceLeft; }
        public void SetRole(bool isAttacker)
        {
            if (attacker == isAttacker && weapon != null && weapon.gameObject.activeSelf == attacker) return;
            if (attacker != isAttacker && pose != Pose.Idle) Idle();
            attacker = isAttacker;
            if (weapon != null) weapon.gameObject.SetActive(attacker);
            if (shield != null) shield.gameObject.SetActive(!attacker);
            HideFragments();
            HideSwordTrails();
        }
        public void Attack(int dir) { direction = dir; SetRole(true); SetPose(Pose.Attack); }
        public void Block(int dir) { direction = dir; SetRole(false); SetPose(Pose.Block); }
        public void Hit() { SetRole(false); SetPose(Pose.Hit); }
        public bool IsDealer => dealer;
        public RectTransform HeldDeck => heldDeck;

        // Turns this cat into a card dealer holding a face-down deck in both paws.
        public void SetDealer(Sprite deckBack)
        {
            if (motion == null) return;
            dealer = true;
            SetRole(false);
            if (heldDeck == null)
            {
                var node = new GameObject("HeldDeck", typeof(RectTransform));
                node.transform.SetParent(motion, false);
                heldDeck = (RectTransform)node.transform;
                heldDeck.sizeDelta = new Vector2(46, 64);
                heldLayers = new Image[4];
                for (var i = 0; i < heldLayers.Length; i++)
                {
                    var layer = new GameObject("Layer" + i, typeof(RectTransform), typeof(Image));
                    layer.transform.SetParent(heldDeck, false);
                    var image = layer.GetComponent<Image>();
                    image.sprite = deckBack;
                    image.preserveAspect = true;
                    image.raycastTarget = false;
                    image.color = i == heldLayers.Length - 1 ? Color.white : new Color(0.74f, 0.83f, 0.88f);
                    var rect = (RectTransform)layer.transform;
                    rect.sizeDelta = heldDeck.sizeDelta;
                    rect.anchoredPosition = new Vector2(-i * 1.6f, -i * 1.4f);
                    heldLayers[i] = image;
                }
            }
            heldDeck.SetAsLastSibling();
        }

        public void Shuffle() => SetPose(Pose.Shuffle);
        public void Deal() => SetPose(Pose.Deal);

        // Keep only arms, weapon and shield visible: the local player's own point of view.
        public void SetFirstPerson(bool enabled)
        {
            // The cat may still be inactive (Awake not run yet), so remember the flag and apply it in Awake too.
            firstPerson = enabled;
            ApplyFirstPersonVisibility();
        }

        // Painted forearm drawn paw-up, then stored upside down so the first-person half turn stands it upright.
        private Sprite firstPersonArm;
        private Sprite sideLeftSprite, sideRightSprite;
        private Vector2 sideLeftSize, sideRightSize;
        public void SetFirstPersonArm(Sprite sprite)
        {
            firstPersonArm = sprite;
            ApplyFirstPersonArms();
        }

        private void ApplyFirstPersonArms()
        {
            if (motion == null || leftArm == null || rightArm == null) return;
            var leftImage = leftArm.GetComponent<Image>();
            var rightImage = rightArm.GetComponent<Image>();
            if (sideLeftSprite == null) { sideLeftSprite = leftImage.sprite; sideLeftSize = leftArm.sizeDelta; }
            if (sideRightSprite == null) { sideRightSprite = rightImage.sprite; sideRightSize = rightArm.sizeDelta; }
            if (firstPerson && firstPersonArm != null)
            {
                var height = sideRightSize.y;
                var size = new Vector2(height * firstPersonArm.rect.width / firstPersonArm.rect.height, height);
                leftImage.sprite = rightImage.sprite = firstPersonArm;
                leftArm.sizeDelta = rightArm.sizeDelta = size;
                leftArm.localScale = new Vector3(-1f, 1f, 1f); // mirrored: the left paw is the right one flipped
                rightArm.localScale = Vector3.one;
            }
            else
            {
                leftImage.sprite = sideLeftSprite; rightImage.sprite = sideRightSprite;
                leftArm.sizeDelta = sideLeftSize; rightArm.sizeDelta = sideRightSize;
                var chunky = firstPerson ? new Vector3(1.7f, 1f, 1f) : Vector3.one;
                leftArm.localScale = rightArm.localScale = chunky;
            }
        }

        private void ApplyFirstPersonVisibility()
        {
            if (motion == null) return;
            ApplyFirstPersonArms();
            foreach (var part in new[] { body, head, leftLeg, rightLeg, tail })
            {
                if (part == null) continue;
                foreach (var image in part.GetComponentsInChildren<Image>(true)) image.enabled = !firstPerson;
            }
        }
        public bool FirstPerson => firstPerson;

        // The rival seen from the first-person camera: it faces the viewer, so attacks lunge toward the
        // camera (scale up, drop down) and hits knock it back, instead of sliding sideways.
        private bool towardCamera;
        public void SetTowardCamera(bool enabled) { towardCamera = enabled; }

        public void Victory() => SetPose(Pose.Victory);
        public void Defeat() => SetPose(Pose.Defeat);
        public void ShowResultVictory() => SetPose(Pose.ResultVictory);
        public void ShowResultDefeat() => SetPose(Pose.ResultDefeat);
        public void Idle() { BeginBlend(0.14f); pose = Pose.Idle; poseStarted = Time.unscaledTime; shatterCounted = false; }
        private void SetPose(Pose next)
        {
            RefreshMotionPreference();
            // Defeat and result poses start instantly; everything else eases in from the last drawn frame.
            var instant = next == Pose.Defeat || next == Pose.ResultVictory || next == Pose.ResultDefeat;
            BeginBlend(instant ? 0f : 0.08f);
            pose = next;
            poseStarted = Time.unscaledTime;
            shatterCounted = false;
        }

        private void Update()
        {
            if (body == null || head == null || weapon == null || shield == null) return;
            var t = Time.unscaledTime - poseStarted;
            if (pose != Pose.Idle && pose != Pose.Defeat && !IsResultPose && t >= 1.28f) { Idle(); t = 0; }
            if (Time.unscaledTime >= nextPrefAt) RefreshMotionPreference();
            if (pose != Pose.Hit) RestoreTint();
            var amp = reducedMotion ? 0.4f : 1f;
            var away = mirror ? 1f : -1f; // away from the opposing cat
            var clock = Time.unscaledTime + phase;
            var bob = Mathf.Sin(clock * 3.1f);
            var breath = Mathf.Sin(clock * 2.1f) * 0.5f + 0.5f;
            root.anchoredPosition = groundAnchor;
            // First person: the held paws drift with the viewer's breathing and weight shifting.
            if (firstPerson) root.anchoredPosition += new Vector2(Mathf.Sin(clock * 0.9f) * 9f, Mathf.Sin(clock * 1.7f) * 6f) * amp;
            // Fighters read larger on the Slap stage; the result-screen cat keeps its own framing.
            var stageScale = IsResultPose ? 1f : DisplayScale;
            root.localScale = new Vector3((mirror ? -1 : 1) * stageScale, stageScale, 1);
            motion.anchoredPosition = new Vector2(0, bob * 1.1f * amp);
            motion.localRotation = Quaternion.identity;
            motion.localScale = Vector3.one;
            body.anchoredPosition = bodyHome;
            body.localScale = new Vector3(bodyScaleHome.x * (1 + 0.006f * breath * amp),
                bodyScaleHome.y * (1 + 0.018f * breath * amp), bodyScaleHome.z);
            head.anchoredPosition = headHome + new Vector2(0, (bob * 1.2f + breath * 0.8f) * amp);
            body.localRotation = Quaternion.identity;
            head.localRotation = Quaternion.Euler(0, 0, bob * 1.5f * amp);
            tail.localRotation = Quaternion.Euler(0, 0,
                Mathf.Sin(clock * 2.4f) * 7 * amp + Mathf.Sin(clock * 5.3f) * 2.5f * amp);
            leftArm.localRotation = Quaternion.identity;
            rightArm.localRotation = Quaternion.identity;
            if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(0, 0, -90);
            if (rightLeg != null) rightLeg.localRotation = Quaternion.identity;
            weapon.localRotation = Quaternion.Euler(0, 0, -90);
            weapon.gameObject.SetActive(attacker && !IsResultPose && !dealer);
            shield.gameObject.SetActive(!attacker && !IsResultPose && !dealer);
            HideFragments();
            HideSwordTrails();
            if (dealer)
            {
                // Both paws cradle the deck in front of the chest.
                leftArm.localRotation = Quaternion.Euler(0, 0, 24);
                rightArm.localRotation = Quaternion.Euler(0, 0, -24);
            }
            if (pose == Pose.Idle) { if (firstPerson) FlipArmsUp(); ApplyBlend(); SyncEquipment(); return; }

            var wave = Mathf.Sin(Mathf.Clamp01(t / 1.2f) * Mathf.PI);
            switch (pose)
            {
                case Pose.Attack:
                    // Root moves toward the other cat; signed direction is based on stage side, never gameplay LEFT/RIGHT.
                    var toward = mirror ? -1f : 1f;
                    var windup = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / 0.22f));
                    var lunge = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - 0.22f) / 0.25f));
                    var recover = 1f - Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - 0.58f) / 0.62f));
                    if (firstPerson)
                        // Your own paws: rise to wind up, then drive up and into the screen.
                        root.anchoredPosition = groundAnchor + new Vector2(0, (-10 * windup + 90 * lunge * recover) * amp);
                    else if (towardCamera)
                    {
                        // The rival winds back, then lunges at the camera.
                        root.anchoredPosition = groundAnchor + new Vector2(0, (8 * windup - 46 * lunge * recover) * amp);
                        root.localScale *= 1f + (-0.03f * windup + 0.22f * lunge * recover) * amp;
                    }
                    else root.anchoredPosition = groundAnchor + new Vector2(toward * (-7 * windup + 51 * lunge * recover) * amp, 0);
                    motion.localRotation = Quaternion.Euler(0, 0, -4 * windup + 7 * lunge * recover);
                    // Your own held fish keeps a shorter arc: it stays in front of you like a swung sword and never
                    // ends up pointing down at the floor.
                    var arc = firstPerson ? 0.55f : 1f;
                    // First person: the arm and fish come all the way back to the held-up rest position by the end.
                    var back = firstPerson ? 1f - Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - 0.55f) / 0.35f)) : 1f;
                    var armZ = (44f * arc * Side * windup - 103f * arc * Side * lunge * recover) * back;
                    rightArm.localRotation = Quaternion.Euler(0, 0, armZ);
                    weapon.localRotation = Quaternion.Euler(0, 0,
                        -90 + armZ + -12f * arc * Side * lunge * recover * back);
                    if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(0, 0, -90 - 5 * wave);
                    if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(0, 0, 5 * wave);
                    break;
                case Pose.Block:
                    leftArm.localRotation = Quaternion.Euler(0, 0, -32f * Side * wave);
                    motion.anchoredPosition += new Vector2(0, -3 * wave * amp);
                    // The blow lands at 0.45 s (the shield shatters): shove the whole cat back and let it settle.
                    var shove = Mathf.Clamp01((t - 0.42f) / 0.05f) *
                        (1f - Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - 0.47f) / 0.30f)));
                    if (firstPerson) root.anchoredPosition = groundAnchor + new Vector2(0, -16f * shove * amp + 30f * wave * amp);
                    else if (towardCamera) root.localScale *= 1f - 0.05f * shove * amp;
                    else root.anchoredPosition = groundAnchor + new Vector2(away * 9f * shove * amp, 0);
                    if (t >= 0.45f)
                    {
                        if (!shatterCounted) { ShieldShatterCount++; shatterCounted = true; }
                        shield.gameObject.SetActive(t < 0.50f || t >= 1.02f);
                        ShowFragments(t);
                    }
                    break;
                case Pose.Hit:
                    // Sharp knockback, squash on impact, rattle that decays, head snap and a brief red flash.
                    var kick = Mathf.Clamp01(t / 0.05f) *
                        (1f - Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - 0.10f) / 0.55f)));
                    var rattle = Mathf.Clamp01(1f - t / 0.45f);
                    var squash = Mathf.Clamp01(t / 0.03f) * Mathf.Clamp01(1f - t / 0.20f);
                    if (firstPerson) root.anchoredPosition = groundAnchor + new Vector2(0, -34f * kick * amp);
                    else if (towardCamera)
                    {
                        // Knocked back into the scene: shrinks away and lifts a little.
                        root.anchoredPosition = groundAnchor + new Vector2(0, 14f * kick * amp);
                        root.localScale *= 1f - 0.08f * kick * amp;
                    }
                    else root.anchoredPosition = groundAnchor + new Vector2(away * 26f * kick * amp, 0);
                    motion.anchoredPosition += new Vector2(Mathf.Sin(t * 70) * 4f * rattle * amp, -7 * wave * amp);
                    motion.localRotation = Quaternion.Euler(0, 0, 8 * wave * amp);
                    motion.localScale = new Vector3(1 + 0.10f * squash * amp, 1 - 0.14f * squash * amp, 1);
                    head.localRotation = Quaternion.Euler(0, 0, 18 * wave * amp);
                    ApplyHitTint(1f - Mathf.Clamp01(t / 0.18f));
                    break;
                case Pose.Victory:
                    motion.anchoredPosition += new Vector2(0, (13 * wave + 6 * Mathf.Abs(Mathf.Sin(t * 9)) * wave) * amp);
                    rightArm.localRotation = Quaternion.Euler(0, 0, -45 * wave);
                    break;
                case Pose.Defeat:
                    motion.anchoredPosition += new Vector2(0, -9);
                    motion.localRotation = Quaternion.Euler(0, 0, -8);
                    head.localRotation = Quaternion.Euler(0, 0, -15);
                    rightArm.localRotation = Quaternion.Euler(0, 0, -32);
                    break;
                case Pose.ResultVictory:
                    var cheer = Mathf.Sin(t * 5.4f);
                    var rise = Mathf.Clamp01(t / 0.5f);
                    root.anchoredPosition = groundAnchor + new Vector2(0,
                        (10 + 10 * Mathf.Max(0, cheer)) * rise);
                    motion.anchoredPosition += new Vector2(0, 5 * cheer * rise);
                    head.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 3.6f) * 7);
                    leftArm.localRotation = Quaternion.Euler(0, 0, 31 + 7 * cheer);
                    rightArm.localRotation = Quaternion.Euler(0, 0, -31 - 7 * cheer);
                    if (leftLeg != null) leftLeg.localRotation = Quaternion.Euler(0, 0, -8 * cheer);
                    if (rightLeg != null) rightLeg.localRotation = Quaternion.Euler(0, 0, 8 * cheer);
                    break;
                case Pose.Shuffle:
                    // Riffle: paws squeeze in and out while the whole cat rocks a little.
                    var riffle = Mathf.Sin(t * 22f);
                    leftArm.localRotation = Quaternion.Euler(0, 0, 24 + 9 * riffle * amp);
                    rightArm.localRotation = Quaternion.Euler(0, 0, -24 + 9 * riffle * amp);
                    motion.anchoredPosition += new Vector2(0, 2.5f * Mathf.Abs(riffle) * amp);
                    head.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 7f) * 4 * amp);
                    break;
                case Pose.Deal:
                    // Right paw flicks the top card forward, then settles back on the deck.
                    var flick = Mathf.Sin(Mathf.Clamp01(t / 0.45f) * Mathf.PI);
                    rightArm.localRotation = Quaternion.Euler(0, 0, -24 - 38 * flick * amp);
                    leftArm.localRotation = Quaternion.Euler(0, 0, 24 + 6 * flick * amp);
                    root.anchoredPosition = groundAnchor + new Vector2((mirror ? -1f : 1f) * 5f * flick * amp, 0);
                    head.localRotation = Quaternion.Euler(0, 0, -5 * flick * amp);
                    break;
                case Pose.ResultDefeat:
                    var settle = Mathf.Clamp01(t / 0.7f);
                    motion.anchoredPosition += new Vector2(0, -10 * settle);
                    head.anchoredPosition += new Vector2(0, -5 * settle);
                    head.localRotation = Quaternion.Euler(0, 0, -16 * settle + Mathf.Sin(t * 2.1f) * 2);
                    leftArm.localRotation = Quaternion.Euler(0, 0, -50 * settle);
                    rightArm.localRotation = Quaternion.Euler(0, 0, 50 * settle);
                    tail.localRotation = Quaternion.Euler(0, 0, -25 * settle + Mathf.Sin(t * 1.7f) * 3);
                    break;
            }
            if (firstPerson) FlipArmsUp();
            ApplyBlend();
            SyncEquipment();
            if (pose == Pose.Attack && t >= 0.23f && t < 0.64f) ShowSwordTrails(t);
        }

        // First person: the paws reach up into the frame from below, so each arm and the fish are turned
        // half a turn about the shoulder; the swing angles computed by the poses stay relative to that.
        private void FlipArmsUp()
        {
            // The paws also lean in a little toward the middle of the screen, as held arms do.
            const float lean = 7f;
            leftArm.localRotation = Quaternion.Euler(0, 0, Z(leftArm) + 180f - lean);
            rightArm.localRotation = Quaternion.Euler(0, 0, Z(rightArm) + 180f + lean);
            // The fish is held head up, ready to chop down at the rival (side-on it hangs head down).
            // Guard: the swing may tilt the fish up to about horizontal, never down at the floor; a pose that would
            // turn it upside down (more than 110 degrees off) goes back to the held-up rest position.
            // The fish art has its head up-left and the grip at the tail, so a Z of about -62 holds it like a sword:
            // tail in the paw, head up and leaning slightly outward so it clears the rival's face.
            var restZ = -62f;
            var offset = Mathf.DeltaAngle(-90f, Z(weapon));
            offset = Mathf.Abs(offset) > 110f ? 0f : Mathf.Clamp(offset, -75f, 75f);
            weapon.localRotation = Quaternion.Euler(0, 0, restZ + offset);
            // Smaller so it reads as held in the paw, not as a second animal beside the cat.
            weapon.localScale = Vector3.one * 0.6f;
        }

        private void RefreshMotionPreference()
        {
            reducedMotion = PlayerPrefs.GetInt("CFS_ReducedMotion", 0) == 1;
            nextPrefAt = Time.unscaledTime + 1f;
        }

        // Ease from the last drawn frame into the new pose (or back to idle) instead of snapping.
        private void BeginBlend(float duration)
        {
            blendFrom = lastApplied;
            blendStart = Time.unscaledTime;
            blendDuration = haveApplied ? duration : 0f;
        }

        private static float Z(RectTransform rect) => rect == null ? 0f : rect.localEulerAngles.z;
        private static void SetZ(RectTransform rect, float z)
        {
            if (rect != null) rect.localRotation = Quaternion.Euler(0, 0, z);
        }

        private void ApplyBlend()
        {
            var elapsed = Time.unscaledTime - blendStart;
            if (blendDuration > 0f && elapsed < blendDuration)
            {
                var s = Mathf.SmoothStep(0, 1, elapsed / blendDuration);
                root.anchoredPosition = Vector2.Lerp(blendFrom.root, root.anchoredPosition, s);
                motion.anchoredPosition = Vector2.Lerp(blendFrom.motion, motion.anchoredPosition, s);
                head.anchoredPosition = Vector2.Lerp(blendFrom.head, head.anchoredPosition, s);
                SetZ(motion, Mathf.LerpAngle(blendFrom.motionZ, Z(motion), s));
                SetZ(head, Mathf.LerpAngle(blendFrom.headZ, Z(head), s));
                SetZ(leftArm, Mathf.LerpAngle(blendFrom.leftArmZ, Z(leftArm), s));
                SetZ(rightArm, Mathf.LerpAngle(blendFrom.rightArmZ, Z(rightArm), s));
                SetZ(tail, Mathf.LerpAngle(blendFrom.tailZ, Z(tail), s));
                SetZ(leftLeg, Mathf.LerpAngle(blendFrom.leftLegZ, Z(leftLeg), s));
                SetZ(rightLeg, Mathf.LerpAngle(blendFrom.rightLegZ, Z(rightLeg), s));
                SetZ(weapon, Mathf.LerpAngle(blendFrom.weaponZ, Z(weapon), s));
            }
            lastApplied = new Applied
            {
                root = root.anchoredPosition, motion = motion.anchoredPosition, head = head.anchoredPosition,
                motionZ = Z(motion), headZ = Z(head), leftArmZ = Z(leftArm), rightArmZ = Z(rightArm),
                tailZ = Z(tail), leftLegZ = Z(leftLeg), rightLegZ = Z(rightLeg), weaponZ = Z(weapon)
            };
            haveApplied = true;
        }

        private void CollectTintTargets()
        {
            // Tint the cat's body parts only; the weapon and shield keep their own colours.
            var found = new System.Collections.Generic.List<Image>();
            foreach (var image in motion.GetComponentsInChildren<Image>(true))
            {
                if (weapon != null && image.transform.IsChildOf(weapon)) continue;
                if (shield != null && image.transform.IsChildOf(shield)) continue;
                found.Add(image);
            }
            tintTargets = found.ToArray();
            tintOriginal = new Color[tintTargets.Length];
            for (var i = 0; i < tintTargets.Length; i++) tintOriginal[i] = tintTargets[i].color;
        }

        private void ApplyHitTint(float flash)
        {
            var strength = flash * (reducedMotion ? 0.5f : 1f);
            for (var i = 0; i < tintTargets.Length; i++)
            {
                if (tintTargets[i] == null) continue;
                var original = tintOriginal[i];
                tintTargets[i].color = Color.Lerp(original, new Color(1f, 0.45f, 0.40f, original.a), strength);
            }
            tinted = true;
        }

        private void RestoreTint()
        {
            if (!tinted) return;
            for (var i = 0; i < tintTargets.Length; i++)
                if (tintTargets[i] != null) tintTargets[i].color = tintOriginal[i];
            tinted = false;
        }

        private void SyncEquipment()
        {
            // Both equipment pivots are children of the common motion rig, but sit above the
            // head in draw order. Follow the actual paw tips after shoulder rotation.
            var rightPaw = rightArm.TransformPoint(new Vector3(0, -rightArm.rect.height * rightArm.pivot.y + 8, 0));
            var leftPaw = leftArm.TransformPoint(new Vector3(0, -leftArm.rect.height * leftArm.pivot.y + 8, 0));
            if (firstPerson)
            {
                // The arms are flipped upright, so each paw is the top edge of its rect: hold the shield and the fish there.
                var corners = new Vector3[4];
                leftArm.GetWorldCorners(corners);
                System.Array.Sort(corners, (a, b) => b.y.CompareTo(a.y));
                leftPaw = (corners[0] + corners[1]) * 0.5f;
                rightArm.GetWorldCorners(corners);
                System.Array.Sort(corners, (a, b) => b.y.CompareTo(a.y));
                rightPaw = (corners[0] + corners[1]) * 0.5f;
            }
            weapon.anchoredPosition = motion.InverseTransformPoint(rightPaw);
            shield.anchoredPosition = (Vector2)motion.InverseTransformPoint(leftPaw) - (firstPerson ? new Vector2(0, 14f) : Vector2.zero);
            shield.localRotation = firstPerson ? Quaternion.Euler(0, 0, Z(leftArm) - 180f) : leftArm.localRotation;
            if (heldDeck != null)
            {
                var middle = motion.InverseTransformPoint((rightPaw + leftPaw) * 0.5f);
                heldDeck.anchoredPosition = new Vector2(middle.x, middle.y + 6f);
                heldDeck.localRotation = Quaternion.Euler(0, 0, pose == Pose.Shuffle ?
                    Mathf.Sin((Time.unscaledTime - poseStarted) * 22f) * 5f : 0f);
            }
        }

        private void CreateSwordTrails()
        {
            for (var i = 0; i < swordTrails.Length; i++)
            {
                var go = new GameObject("SwordTrail" + i, typeof(RectTransform), typeof(Image));
                go.transform.SetParent(transform, false);
                var trail = go.GetComponent<Image>();
                trail.sprite = weaponImage.sprite;
                trail.preserveAspect = true;
                trail.raycastTarget = false;
                ((RectTransform)go.transform).sizeDelta = weapon.sizeDelta;
                ((RectTransform)go.transform).pivot = weapon.pivot;
                swordTrails[i] = trail;
            }
            HideSwordTrails();
        }

        private void HideSwordTrails()
        {
            foreach (var trail in swordTrails) if (trail != null) trail.enabled = false;
        }

        private void ShowSwordTrails(float t)
        {
            var center = root.InverseTransformPoint(weapon.position);
            for (var i = 0; i < swordTrails.Length; i++)
            {
                var trail = swordTrails[i];
                if (trail == null) continue;
                trail.enabled = true;
                trail.sprite = weaponImage.sprite;
                trail.rectTransform.anchoredPosition = new Vector2(center.x - (i + 1) * 9f,
                    center.y + Side * (i + 1) * 8f);
                trail.rectTransform.localRotation = Quaternion.Inverse(root.rotation) * weapon.rotation;
                trail.color = new Color(0.66f, 0.96f, 1f,
                    (1f - Mathf.Clamp01((t - 0.23f) / 0.41f)) * (0.26f - i * 0.055f));
            }
        }

        private void CreateShieldBreakEffect()
        {
            var flash = new GameObject("ShieldImpactFlash", typeof(RectTransform), typeof(Image));
            flash.transform.SetParent(transform, false);
            impactFlash = flash.GetComponent<Image>();
            impactFlash.sprite = shieldImage.sprite;
            impactFlash.raycastTarget = false;
            var flashRect = (RectTransform)flash.transform;
            flashRect.anchoredPosition = Vector2.zero;
            flashRect.sizeDelta = new Vector2(130, 130);
            for (var i = 0; i < cracks.Length; i++)
            {
                var node = new GameObject("ShieldCrack" + i, typeof(RectTransform), typeof(Image));
                node.transform.SetParent(transform, false);
                var line = node.GetComponent<Image>();
                line.color = new Color(0.92f, 0.98f, 1f, 0.94f);
                line.raycastTarget = false;
                var rect = (RectTransform)node.transform;
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = new Vector2(5, i == 0 ? 73 : 58);
                rect.localRotation = Quaternion.Euler(0, 0, i == 0 ? 37 : -29);
                cracks[i] = line;
            }
            for (var i = 0; i < fragments.Length; i++)
            {
                var node = new GameObject("ShieldShard" + i, typeof(RectTransform), typeof(Image));
                node.transform.SetParent(transform, false);
                var shard = node.GetComponent<Image>();
                shard.sprite = shieldImage.sprite;
                shard.type = Image.Type.Filled;
                shard.fillMethod = Image.FillMethod.Radial360;
                shard.fillOrigin = i % 4;
                shard.fillAmount = 0.20f;
                shard.raycastTarget = false;
                ((RectTransform)node.transform).sizeDelta = new Vector2(105, 105);
                fragments[i] = shard;
            }
            HideFragments();
        }

        private void HideFragments()
        {
            if (impactFlash != null) impactFlash.enabled = false;
            foreach (var crack in cracks) if (crack != null) crack.enabled = false;
            foreach (var shard in fragments) if (shard != null) shard.enabled = false;
        }

        private void ShowFragments(float t)
        {
            var elapsed = t - 0.45f;
            var center = (Vector2)root.InverseTransformPoint(shield.TransformPoint(new Vector3(0,
                (0.5f - shield.pivot.y) * shield.rect.height, 0)));
            impactFlash.rectTransform.anchoredPosition = center;
            impactFlash.enabled = elapsed < 0.18f;
            impactFlash.color = new Color(1, 0.94f, 0.62f, Mathf.Clamp01(1 - elapsed / 0.18f));
            for (var i = 0; i < cracks.Length; i++)
            {
                cracks[i].enabled = t < 0.53f;
                cracks[i].rectTransform.anchoredPosition = center + new Vector2(i == 0 ? -9 : 12, 0);
            }
            for (var i = 0; i < fragments.Length; i++)
            {
                var shard = fragments[i];
                shard.enabled = t >= 0.50f && t < 1.02f;
                var angle = i * Mathf.PI * 2 / fragments.Length;
                ((RectTransform)shard.transform).anchoredPosition = center +
                    new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Mathf.Min(76, elapsed * 140);
                shard.transform.localRotation = Quaternion.Euler(0, 0, elapsed * (i % 2 == 0 ? 190 : -190));
                shard.color = new Color(1, 1, 1, Mathf.Clamp01((1.02f - t) / 0.30f));
            }
        }
    }
}
