Teleroboxer is a 1995 first-person sci-fi boxing video game developed by Nintendo R&D1 and published by Nintendo. Set in the 22nd century, players remotely pilot a giant fighting robot named Harry through a tournament against mechanical opponents, utilizing the Virtual Boy's stereoscopic 3D parallax graphics and dual D-pad controller.

Teleroboxer


Reviews	6.2/10
·5.9/10
Initial release date	July 21, 1995
Platforms	Nintendo Switch +1 more


Gameplay & Mechanics

• Dual D-Pad Controls: The game uses the Virtual Boy controller's two D-pads alongside the L and R shoulder buttons to independently control Harry's left and right hands for blocking, dodging, ducking, and angling jabs, hooks, uppercuts, and body blows.
• Special Attacks: Holding specific guard or dodge positions charges Harry's fists to unleash rapid-fire "Machine-Gun" punches, though mistiming a charge leaves the robot vulnerable to counterattacks.
• Tournament Progression: Matches take place across five one-minute rounds against a roster of seven main robotic challengers, with an eighth secret boss—the Legendary Champion, Bamsham—unlocked only by defeating all seven opponents without recording a single loss.
• Battery Save & Auto-Pause: Cartridges include SRAM battery backup to record wins and losses, as well as an optional Automatic Pause feature between rounds designed to give players eye-strain breaks while regenerating stamina.

Platforms & Availability

• Original Release: Launched as a Virtual Boy launch title in Japan on July 21, 1995, and in North America on August 14, 1995. Loose original cartridges typically sell for around $25 to $50 on secondary marketplaces, while complete-in-box copies generally range from $50 to $85.
• Modern Re-release: Added to the Nintendo Switch Online "Virtual Boy – Nintendo Classics" library worldwide on February 17, 2026, with its soundtrack later added to Nintendo Music on July 31, 2026.
For further reference, you can view the Teleroboxer Wikipedia entry, the Teleroboxer Nintendo Wiki page, or the Teleroboxer TV Tropes page. Full move lists and controller diagrams are available in the Teleroboxer Instruction Booklet, while boss strategies and walkthroughs can be found on GameFAQs, Planet Virtual Boy, and the r/VirtualBoy community.
Are you looking for gameplay strategies and boss guides, full control/move lists, or how to play it on modern hardware? Let me know so I can focus on what you need most.
+12
• 
Wikipedia
Teleroboxer - Wikipedia
Teleroboxer uses a red-and-black color scheme and uses parallax, an optical trick that is used to simulate a 3D effect.
• 
Nintendo | Fandom
Teleroboxer | Nintendo | Fandom
Developer(s) Nintendo R&D1 ### Harry is the name given to the robot. Johnny Bysel - One of the teleroboxing opponents. The game wa...
• 
YouTube·LukeyDukey
Teleroboxer Review | A Virtual Boy Knock-Out - LukeyDukey
Aug 26, 2024 — The game’s premise involves Terra Robotics technology from the 22nd century, Players control a robot named Harry, fighting through...
2m
Show all

create a telero boxer clone with the same seperate pieces assembled to becoem an apponent and your fists in front of you in Unity 7

You can build a Teleroboxer clone in Unity 7 by assembling the opponent from independent, multi-part sprite or 3D limbs paired with dual-hand first-person player controls. Because the original Virtual Boy game achieved its stereoscopic depth by layering separate limbs (Head, Torso, LeftArm, RightArm, Pelvis) at distinct Z-depths rather than using baked full-body animations, a modular hierarchy in Unity replicates both the visual style and per-limb hit detection.

1. Scene & Hierarchy Architecture

Organize your scene with a fixed first-person camera (Z = -5) facing an arena ring, with the player rig attached to the camera and the opponent positioned at Z = 0:
• MainCamera (Player Root):
	• LeftFistAnchor -> LeftFistVisual (Sprite/Mesh + BoxCollider)
	• RightFistAnchor -> RightFistVisual (Sprite/Mesh + BoxCollider)
• OpponentRoot (at 0, 0, 0):
	• Torso (Z = 0.0) — Core body and health/stamina state.
	• Head (Z = -0.15) — Child of Torso; takes high-zone headshots.
	• Pelvis (Z = 0.05) — Anchors lower-body sway.
	• LeftShoulder (Z = -0.25) -> LeftForearm -> LeftFist (Opponent's left arm, screenspace right).
	• RightShoulder (Z = -0.25) -> RightForearm -> RightFist (Opponent's right arm, screenspace left).

2. Modular Opponent Assembler (OpponentAssembler.cs)

Attach this script to OpponentRoot. It procedurally constructs the opponent's hierarchical pieces (using Unity primitives or your own sprite renderers), enforces the Virtual Boy-style Z-layer offsets, and drives independent limb telegraphing and hit reactions.

same Red on black

To build a Teleroboxer clone in Unity 7 with the authentic Virtual Boy red-on-black aesthetic and separately articulated robot parts, structure your project around a strict 4-shade monochrome palette, a hierarchical limb rig for the opponent, and independent left/right fist controllers in first-person view.

1. Virtual Boy Red-on-Black Visual Pipeline

The Virtual Boy hardware renders exclusively on a pure black background (#000000) using three red intensities (dark, medium, bright).
• 4-Color Palette Setup: Create an unlit material or a URP Full-Screen Post-Processing Shader that quantizes luminance into four exact values:
	• Void Black: #000000 (Background & deep shadows)
	• Dark Red: #550000 (Midground armor & recessed joints)
	• Medium Red: #AA0000 (Primary robot plating & forearms)
	• Bright Red: #FF0000 (Highlights, optical visors, impact sparks, & wireframes)
• Depth Separation (Simulated Parallax): Because true stereoscopic 3D isn't visible on a standard monitor, fake the Virtual Boy's depth layers by assigning darker reds to torso/back pieces and brighter reds with crisp 1px #FF0000 rim highlights to forward-moving fists.
• Scanline & CRT/LED Grid Overlay: Add a subtle horizontal scanline overlay on a UI Canvas (Screen Space - Overlay) to replicate the oscillating LED mirror array of the original hardware.

2. Articulated Opponent Assembly (Hierarchical Rig)

In Teleroboxer, opponents are composed of floating/segmented mechanical parts that telegraph attacks by shifting independently before striking.
Show Code
Download diagram SVG
• Modular Parts: Keep each segment (Head, Torso, UpperArm, Forearm, Fist) as a separate child mesh or sprite billboard so they can recoil, detach, or shake independently when hit.
• Telegraph System: Before an opponent throws a punch, animate the specific ShoulderPivot pulling back for 0.35s while flashing its Fist material between #AA0000 and #FF0000 with a high-pitched piezo audio chirp.

3. First-Person Player Fists & Dual-Hand Controls

Replicate the Virtual Boy's dual D-pad layout by mapping left-hand and right-hand inputs independently on keyboard or dual-stick gamepad.

Action	Left Hand (Keyboard / Pad)	Right Hand (Keyboard / Pad)	Mechanic
Jab (High)	W / Left Stick Up + Q	I / Right Stick Up + O	Fast straight punch to opponent's head
Body Blow (Low)	S / Left Stick Down + Q	K / Right Stick Down + O	Hits exposed torso when opponent guards high
High Guard	Hold A / Left Bumper (LB)	Hold J / Right Bumper (RB)	Raises forearm shield to block head shots
Low Guard	Hold Z / Left Trigger (LT)	Hold M / Right Trigger (RT)	Lowers forearm shield to block body blows
Dodge Left / Right	Tap A + J together	Tap D + L together	Shifts camera X-offset to evade straight punches


4. Core Unity 7 C# Scripts


A. Player Dual-Fist Controller (PlayerFistController.cs)

Attach this to your First-Person Camera rig to manage independent left/right punching, blocking, and charge states.
csharp
using UnityEngine;
using System.Collections;

public class PlayerFistController : MonoBehaviour
{
    [Header("Fist Transforms")]
    public Transform leftFist;
    public Transform rightFist;

    [Header("Positions (Local Space)")]
    public Vector3 leftIdlePos = new Vector3(-0.45f, -0.35f, 0.8f);
    public Vector3 rightIdlePos = new Vector3(0.45f, -0.35f, 0.8f);
    public Vector3 guardOffset = new Vector3(0.2f, 0.25f, -0.1f);
    public float punchReach = 1.4f;
    public float punchSpeed = 14f;

    public bool IsLeftGuarding { get; private set; }
    public bool IsRightGuarding { get; private set; }
    private bool leftBusy;
    private bool rightBusy;

    void Update()
    {
        // Guard States (Hold Left Shift / Right Shift)
        IsLeftGuarding = Input.GetKey(KeyCode.LeftShift) && !leftBusy;
        IsRightGuarding = Input.GetKey(KeyCode.RightShift) && !rightBusy;

        if (!leftBusy)
        {
            Vector3 targetL = IsLeftGuarding ? leftIdlePos + guardOffset : leftIdlePos;
            leftFist.localPosition = Vector3.Lerp(leftFist.localPosition, targetL, Time.deltaTime * 15f);
        }

        if (!rightBusy)
        {
            Vector3 targetR = IsRightGuarding ? rightIdlePos + new Vector3(-guardOffset.x, guardOffset.y, guardOffset.z) : rightIdlePos;
            rightFist.localPosition = Vector3.Lerp(rightFist.localPosition, targetR, Time.deltaTime * 15f);
        }

        // Punches (Q = Left Jab, E = Right Jab)
        if (Input.GetKeyDown(KeyCode.Q) && !leftBusy)
            StartCoroutine(ThrowPunch(leftFist, leftIdlePos, true));

        if (Input.GetKeyDown(KeyCode.E) && !rightBusy)
            StartCoroutine(ThrowPunch(rightFist, rightIdlePos, false));
    }

    private IEnumerator ThrowPunch(Transform fist, Vector3 origin, bool isLeft)
    {
        if (isLeft) leftBusy = true; else rightBusy = true;

        // Converge toward center screen on impact
        Vector3 strikeTarget = new Vector3(0f, origin.y + 0.25f, origin.z + punchReach);

        // Extend
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime * punchSpeed;
            fist.localPosition = Vector3.Lerp(origin, strikeTarget, t);
            yield return null;
        }

        // Trigger hit check at apex
        CheckHitOpponent();

        // Retract
        t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime * (punchSpeed * 0.8f);
            fist.localPosition = Vector3.Lerp(strikeTarget, origin, t);
            yield return null;
        }

        if (isLeft) leftBusy = false; else rightBusy = false;
    }

    private void CheckHitOpponent()
    {
        // Raycast forward from camera center to detect opponent head/torso/guard
        if (Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, 3.0f))
        {
            if (hit.collider.TryGetComponent<OpponentPart>(out var part))
            {
                part.ReceiveImpact(10);
            }
        }
    }
}
Use code with caution.

B. Modular Opponent Limb & Hit Reaction (OpponentPart.cs)

Attach this to each separate piece of the opponent (Head, Torso, LeftForearm, RightForearm) so each piece reacts physically and routes damage properly.
csharp
using UnityEngine;
using System.Collections;

public class OpponentPart : MonoBehaviour
{
    public enum PartType { Head, Torso, GuardShield }
    public PartType partType;
    public OpponentBrain brain;

    private Vector3 initialLocalPos;
    private Renderer partRenderer;
    private Color baseColor;

    void Start()
    {
        initialLocalPos = transform.localPosition;
        partRenderer = GetComponent<Renderer>();
        baseColor = partRenderer.material.color;
    }

    public void ReceiveImpact(int damage)
    {
        if (partType == PartType.GuardShield)
        {
            // Blocked! Play metallic clang & recoil guard slightly
            StartCoroutine(RecoilRoutine(new Vector3(0f, 0f, 0.08f), new Color(0.66f, 0f, 0f)));
            return;
        }

        // Clean hit to Head or Torso
        brain.TakeDamage(damage, partType);
        StartCoroutine(RecoilRoutine(new Vector3(Random.Range(-0.1f, 0.1f), 0.12f, 0.25f), Color.red));
    }

    private IEnumerator RecoilRoutine(Vector3 knockback, Color flashColor)
    {
        transform.localPosition = initialLocalPos + knockback;
        partRenderer.material.color = flashColor;

        yield return new WaitForSeconds(0.08f);

        partRenderer.material.color = baseColor;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime * 12f;
            transform.localPosition = Vector3.Lerp(transform.localPosition, initialLocalPos, t);
            yield return null;
        }
    }
}
Use code with caution.

5. Recommended Scene Setup Steps

1. Camera: Set Main Camera Clear Flags to Solid Color with pure black (#000000), and Field of View to 50 so the opponent's segmented limbs fill the center frame.
2. 2.5D vs. 3D Parts: You can either build each limb out of low-poly faceted 3D meshes with flat red materials (Unlit/Color) or use high-contrast 2D sprite cutouts arranged along the Z-axis (Z = 2.0 for Torso, Z = 1.7 for Forearms, Z = 1.5 for Fists) to match the layered sprite scaling of the 1995 original.
3. Hit-Stop & Sparks: When a punch connects cleanly, freeze Time.timeScale = 0f for 0.04s (using WaitForSecondsRealtime) and spawn a burst of 1-pixel #FF0000 square particles at the contact point.
Would you like me to expand this with:
Opponent AI state machine (telegraphing jabs, hooks, and Machine-Gun combos)2.5D layered sprite vs. 3D faceted robot part shaders (including a URP red-monochrome quantization shader)A complete downloadable Unity starter package with pre-wired scripts and procedural 1995 piezo sound effects?

Opponent AI state machine (telegraphing jabs, hooks, and Machine-Gun combos)

To implement a Teleroboxer opponent AI in Unity 7, use a coroutine-driven state machine that physically manipulates the opponent's modular limbs (LeftShoulderPivot, RightShoulderPivot, LeftForearm, RightForearm, TorsoCore). In the 1995 original, every attack is readable through distinct limb positioning and brightness shifts (#AA0000 -> #FF0000) before the strike lands.

1. Attack & Telegraph Architecture


Attack Type	Limb Movement (Telegraph)	Visual Tell (Red-on-Black)	Player Counter
Straight Jab	Single shoulder pulls straight back (Z + 0.35) for 0.45s	Striking fist flashes #FF0000 twice	High Guard (Left/Right Shift) or Dodge
Wide Hook	Arm swings wide outward (X ± 0.65) and rotates 45° for 0.60s	Shoulder + forearm pulse #FF0000	Opposite-side Dodge or quick straight Jab interrupt
Machine-Gun Combo	Both arms pump rapidly in place (0.75s charge), followed by 4–6 alternating strikes	Both fists strobe #FF0000 rapidly; torso leans forward	Hold both guards (Left + Right Shift) or duck/dodge late


2. Opponent AI State Machine (OpponentBrain.cs)

Attach this script to OpponentRoot. It coordinates with the OpponentPart components on your segmented limbs, handles high/low guard switching, executes telegraphed jabs, hooks, and Machine-Gun combos, and exposes a counter-hit stun window if the player interrupts a wind-up.
csharp
using System.Collections;
using UnityEngine;

public class OpponentBrain : MonoBehaviour
{
    public enum AIState { Idle, Guarding, Telegraphing, Attacking, Stunned, KnockedDown }
    public AIState CurrentState { get; private set; } = AIState.Idle;

    [Header("Stats")]
    public int maxHealth = 100;
    public int currentHealth;

    [Header("Modular Limb Pivots")]
    public Transform torsoCore;
    public Transform leftShoulderPivot;
    public Transform rightShoulderPivot;
    public Transform leftFist;
    public Transform rightFist;

    [Header("Renderers for Red-on-Black Telegraphing")]
    public Renderer leftFistRenderer;
    public Renderer rightFistRenderer;

    [Header("Virtual Boy 4-Shade Palette")]
    public Color darkRed = new Color(0.33f, 0f, 0f);     // #550000
    public Color medRed = new Color(0.67f, 0f, 0f);      // #AA0000
    public Color brightRed = new Color(1f, 0f, 0f);      // #FF0000

    [Header("Combat Timings")]
    public float decisionInterval = 1.1f;
    public float counterStunDuration = 0.9f;

    [Header("Player Reference")]
    public PlayerFistController player;

    private Vector3 leftShoulderRest;
    private Vector3 rightShoulderRest;
    private Vector3 torsoRest;
    private Coroutine activeRoutine;

    private void Start()
    {
        currentHealth = maxHealth;
        leftShoulderRest = leftShoulderPivot.localPosition;
        rightShoulderRest = rightShoulderPivot.localPosition;
        torsoRest = torsoCore.localPosition;

        SetFistColor(leftFistRenderer, medRed);
        SetFistColor(rightFistRenderer, medRed);

        activeRoutine = StartCoroutine(AILoop());
    }

    private IEnumerator AILoop()
    {
        while (currentHealth > 0)
        {
            CurrentState = AIState.Idle;
            ResetLimbs();

            // Rhythmic mechanical idle bob
            float elapsed = 0f;
            while (elapsed < decisionInterval)
            {
                elapsed += Time.deltaTime;
                float bob = Mathf.Sin(Time.time * 5f) * 0.05f;
                torsoCore.localPosition = torsoRest + new Vector3(0f, bob, 0f);
                yield return null;
            }

            // Pick next tactical action
            float roll = Random.value;
            if (roll < 0.25f)
            {
                yield return StartCoroutine(GuardRoutine(1.2f));
            }
            else if (roll < 0.60f)
            {
                bool useLeft = Random.value > 0.5f;
                yield return StartCoroutine(StraightJabRoutine(useLeft));
            }
            else if (roll < 0.85f)
            {
                bool useLeft = Random.value > 0.5f;
                yield return StartCoroutine(WideHookRoutine(useLeft));
            }
            else
            {
                yield return StartCoroutine(MachineGunComboRoutine());
            }
        }
    }

    // 1. GUARD STATE: Raises forearms to cover Head/Torso
    private IEnumerator GuardRoutine(float duration)
    {
        CurrentState = AIState.Guarding;
        Vector3 guardL = leftShoulderRest + new Vector3(-0.25f, 0.2f, -0.25f);
        Vector3 guardR = rightShoulderRest + new Vector3(0.25f, 0.2f, -0.25f);

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            leftShoulderPivot.localPosition = Vector3.Lerp(leftShoulderPivot.localPosition, guardL, Time.deltaTime * 12f);
            rightShoulderPivot.localPosition = Vector3.Lerp(rightShoulderPivot.localPosition, guardR, Time.deltaTime * 12f);
            yield return null;
        }
    }

    // 2. STRAIGHT JAB: Pulls one arm straight back, flashes #FF0000, snaps forward
    private IEnumerator StraightJabRoutine(bool isLeft)
    {
        Transform shoulder = isLeft ? leftShoulderPivot : rightShoulderPivot;
        Vector3 restPos = isLeft ? leftShoulderRest : rightShoulderRest;
        Renderer fistRend = isLeft ? leftFistRenderer : rightFistRenderer;

        // Telegraph Phase
        CurrentState = AIState.Telegraphing;
        Vector3 windupPos = restPos + new Vector3(0f, 0.1f, 0.35f);
        float windupTime = 0.45f;
        float t = 0f;

        while (t < windupTime)
        {
            t += Time.deltaTime;
            shoulder.localPosition = Vector3.Lerp(restPos, windupPos, t / windupTime);
            // Pulse between #AA0000 and #FF0000
            SetFistColor(fistRend, Mathf.PingPong(t * 14f, 1f) > 0.5f ? brightRed : medRed);
            yield return null;
        }

        // Strike Phase
        CurrentState = AIState.Attacking;
        SetFistColor(fistRend, brightRed);
        Vector3 strikePos = restPos + new Vector3(isLeft ? -0.2f : 0.2f, 0.05f, -1.15f);

        yield return StartCoroutine(MoveLimb(shoulder, windupPos, strikePos, 0.12f));
        EvaluatePlayerHit(12, isHook: false);
        yield return new WaitForSeconds(0.1f);

        // Recover Phase
        SetFistColor(fistRend, medRed);
        yield return StartCoroutine(MoveLimb(shoulder, strikePos, restPos, 0.25f));
    }

    // 3. WIDE HOOK: Swings arm outward horizontally before sweeping inward
    private IEnumerator WideHookRoutine(bool isLeft)
    {
        Transform shoulder = isLeft ? leftShoulderPivot : rightShoulderPivot;
        Vector3 restPos = isLeft ? leftShoulderRest : rightShoulderRest;
        Renderer fistRend = isLeft ? leftFistRenderer : rightFistRenderer;

        // Telegraph Phase (Wide lateral extension)
        CurrentState = AIState.Telegraphing;
        float sideSign = isLeft ? 1f : -1f;
        Vector3 widePos = restPos + new Vector3(sideSign * 0.65f, 0.15f, 0.2f);
        Quaternion wideRot = Quaternion.Euler(0f, 0f, sideSign * -35f);

        float windupTime = 0.60f;
        float t = 0f;
        while (t  0.4f ? brightRed : medRed);
            yield return null;
        }

        // Sweeping Strike Phase
        CurrentState = AIState.Attacking;
        SetFistColor(fistRend, brightRed);
        Vector3 hookImpactPos = restPos + new Vector3(-sideSign * 0.35f, 0.05f, -1.05f);
        Quaternion hookImpactRot = Quaternion.Euler(0f, 0f, sideSign * 25f);

        float strikeTime = 0.16f;
        t = 0f;
        while (t  0.5f;
            SetFistColor(leftFistRenderer, flash ? brightRed : darkRed);
            SetFistColor(rightFistRenderer, !flash ? brightRed : darkRed);
            yield return null;
        }

        CurrentState = AIState.Attacking;
        int punchCount = 5;
        for (int i = 0; i < punchCount; i++)
        {
            bool isLeft = (i % 2 == 0);
            Transform shoulder = isLeft ? leftShoulderPivot : rightShoulderPivot;
            Vector3 restPos = isLeft ? leftShoulderRest : rightShoulderRest;
            Renderer fistRend = isLeft ? leftFistRenderer : rightFistRenderer;

            SetFistColor(fistRend, brightRed);
            Vector3 burstTarget = restPos + new Vector3(isLeft ? -0.15f : 0.15f, 0f, -1.1f);

            yield return StartCoroutine(MoveLimb(shoulder, restPos, burstTarget, 0.07f));
            EvaluatePlayerHit(6, isHook: false);
            yield return StartCoroutine(MoveLimb(shoulder, burstTarget, restPos, 0.07f));
            SetFistColor(fistRend, medRed);
        }

        yield return new WaitForSeconds(0.25f);
    }

    private void EvaluatePlayerHit(int damage, bool isHook)
    {
        if (player == null) return;

        // Check if player is actively guarding
        bool blocked = isHook
            ? (player.IsLeftGuarding && player.IsRightGuarding) // Hooks require double guard or dodge
            : (player.IsLeftGuarding || player.IsRightGuarding);

        if (blocked)
        {
            Debug.Log("Player blocked opponent strike!");
            // Optional: trigger block spark & chip damage
        }
        else
        {
            Debug.Log($"Player hit for {damage} damage!");
            // Optional: call player.TakeDamage(damage) & camera shake
        }
    }

    public void TakeDamage(int damage, OpponentPart.PartType hitPart)
    {
        if (CurrentState == AIState.KnockedDown) return;

        // Counter-hit bonus: hitting the opponent during Telegraphing interrupts the attack!
        if (CurrentState == AIState.Telegraphing)
        {
            damage = Mathf.RoundToInt(damage * 1.5f);
Use code with caution.
if (activeRoutine != null) StopCoroutine(activeRoutine);
activeRoutine = StartCoroutine(CounterStunRoutine());
}
currentHealth = Mathf.Max(0, currentHealth - damage);
if (currentHealth == 0)
{
if (activeRoutine != null) StopCoroutine(activeRoutine);
CurrentState = AIState.KnockedDown;
StartCoroutine(KnockdownRoutine());
}
}
private IEnumerator CounterStunRoutine()
{
CurrentState = AIState.Stunned;
ResetLimbs();
SetFistColor(leftFistRenderer, darkRed);
SetFistColor(rightFistRenderer, darkRed);
// Head/Torso snaps back during counter-stun
torsoCore.localPosition = torsoRest + new Vector3(0f, 0.1f, 0.35f);
yield return new WaitForSeconds(counterStunDuration);
SetFistColor(leftFistRenderer, medRed);
SetFistColor(rightFistRenderer, medRed);
activeRoutine = StartCoroutine(AILoop());
}
private IEnumerator KnockdownRoutine()
{
float t = 0f;
Vector3 startPos = transform.localPosition;
Vector3 downPos = startPos + new Vector3(0f, -2.5f, 0.8f);
Quaternion downRot = Quaternion.Euler(-45f, 0f, 0f);
while (t < 1f)
{
t += Time.deltaTime * 2f;
transform.localPosition = Vector3.Lerp(startPos, downPos, t);
transform.localRotation = Quaternion.Slerp(Quaternion.identity, downRot, t);
yield return null;
}
}
private IEnumerator MoveLimb(Transform limb, Vector3 from, Vector3 to, float duration)
{
float t = 0f;
while (t < duration)
{
t += Time.deltaTime;
limb.localPosition = Vector3.Lerp(from, to, t / duration);
yield return null;
}
limb.localPosition = to;
}
private void ResetLimbs()
{
leftShoulderPivot.localPosition = leftShoulderRest;
rightShoulderPivot.localPosition = rightShoulderRest;
leftShoulderPivot.localRotation = Quaternion.identity;
rightShoulderPivot.localRotation = Quaternion.identity;
torsoCore.localPosition = torsoRest;
}
private void SetFistColor(Renderer rend, Color c)
{
if (rend != null) rend.material.color = c;
}
}
---

### 3. Integrating Counter-Hits & Guard Colliders
*   **Dynamic Guard Colliders:** When `CurrentState == AIState.Guarding`, enable the `Collider` components on your opponent's `LeftForearm` and `RightForearm` (set to `OpponentPart.PartType.GuardShield`) and disable them during `Telegraphing` and `Attacking` so the opponent's head and torso open up naturally when they wind up a punch.
*   **Counter-Hit Reward:** Because `TakeDamage` checks for `CurrentState == AIState.Telegraphing`, landing a fast jab right as the opponent's fist flashes `#FF0000` cancels their Machine-Gun combo or hook, deals `1.5x` damage, and dims their fists to `#550000` (`darkRed`) during a `0.9s` stun window.

<FollowUp>
Would you like to add:

* **Player dodging & ducking mechanics** (camera sway and invulnerability frames to evade Wide Hooks and Machine-Gun combos)
* **A URP Red-on-Black 4-shade quantization shader + scanline overlay**
* **Procedural 1995 Virtual Boy piezo sound effects** (telegraph chirps, metallic guard clangs, and bass thuds)

Let me know which part you want to build next.
</FollowUp>

**Dynamic Guard Colliders:** When `CurrentState == AIState.Guarding`, enable the `Collider` components on your opponent's `LeftForearm` and `RightForearm` (set to `OpponentPart.PartType.GuardShield`) and disable them during `Telegraphing` and `Attacking` so the opponent's head and torso open up naturally when they wind up a punch.

To wire up Dynamic Guard Colliders cleanly without forgetting to disable them on state transitions or interrupts, centralize all state changes through a SetState(AIState newState) helper inside OpponentBrain.cs. This guarantees that whenever the opponent enters Guarding, their forearm colliders (LeftForearm, RightForearm) activate to block incoming punches, and whenever they transition into Telegraphing, Attacking, Idle, or Stunned, those colliders immediately disable—exposing the Head and Torso hitboxes.

1. Updated OpponentBrain.cs with Dynamic Guard Colliders

Add the leftForearmCollider and rightForearmCollider fields to OpponentBrain, route state changes through SetState(), and ensure OpponentPart is initialized on both forearms as GuardShield.
csharp
using System.Collections;
using UnityEngine;

public class OpponentBrain : MonoBehaviour
{
    public enum AIState { Idle, Guarding, Telegraphing, Attacking, Stunned, KnockedDown }
    public AIState CurrentState { get; private set; } = AIState.Idle;

    [Header("Stats")]
    public int maxHealth = 100;
    public int currentHealth;

    [Header("Modular Limb Pivots")]
    public Transform torsoCore;
    public Transform leftShoulderPivot;
    public Transform rightShoulderPivot;
    public Transform leftFist;
    public Transform rightFist;

    [Header("Dynamic Guard Colliders (Forearms)")]
    public Collider leftForearmCollider;
    public Collider rightForearmCollider;

    [Header("Renderers for Red-on-Black Telegraphing")]
    public Renderer leftFistRenderer;
    public Renderer rightFistRenderer;
    public Renderer leftForearmRenderer;
    public Renderer rightForearmRenderer;

    [Header("Virtual Boy 4-Shade Palette")]
    public Color darkRed = new Color(0.33f, 0f, 0f);     // #550000
    public Color medRed = new Color(0.67f, 0f, 0f);      // #AA0000
    public Color brightRed = new Color(1f, 0f, 0f);      // #FF0000

    [Header("Combat Timings")]
    public float decisionInterval = 1.1f;
    public float counterStunDuration = 0.9f;

    [Header("Player Reference")]
    public PlayerFistController player;

    private Vector3 leftShoulderRest;
    private Vector3 rightShoulderRest;
    private Vector3 torsoRest;
    private Coroutine activeRoutine;

    private void Awake()
    {
        SetupGuardPart(leftForearmCollider);
        SetupGuardPart(rightForearmCollider);
    }

    private void SetupGuardPart(Collider col)
    {
        if (col == null) return;

        if (!col.TryGetComponent<OpponentPart>(out var part))
            part = col.gameObject.AddComponent<OpponentPart>();

        part.partType = OpponentPart.PartType.GuardShield;
        part.brain = this;
        col.enabled = false;
    }

    private void Start()
    {
        currentHealth = maxHealth;
        leftShoulderRest = leftShoulderPivot.localPosition;
        rightShoulderRest = rightShoulderPivot.localPosition;
        torsoRest = torsoCore.localPosition;

        SetFistColor(leftFistRenderer, medRed);
        SetFistColor(rightFistRenderer, medRed);

        SetState(AIState.Idle);
        activeRoutine = StartCoroutine(AILoop());
    }

    // Centralized state machine transition: automatically toggles guard colliders
    private void SetState(AIState newState)
    {
        CurrentState = newState;

        bool isGuarding = (newState == AIState.Guarding);
        if (leftForearmCollider != null) leftForearmCollider.enabled = isGuarding;
        if (rightForearmCollider != null) rightForearmCollider.enabled = isGuarding;

        // Brighten forearms slightly (#AA0000 -> #FF0000) while active as shields
        Color shieldTint = isGuarding ? brightRed : medRed;
        SetFistColor(leftForearmRenderer, shieldTint);
        SetFistColor(rightForearmRenderer, shieldTint);
    }

    private IEnumerator AILoop()
    {
        while (currentHealth > 0)
        {
            SetState(AIState.Idle);
            ResetLimbs();

            float elapsed = 0f;
            while (elapsed < decisionInterval)
            {
                elapsed += Time.deltaTime;
                float bob = Mathf.Sin(Time.time * 5f) * 0.05f;
                torsoCore.localPosition = torsoRest + new Vector3(0f, bob, 0f);
                yield return null;
            }

            float roll = Random.value;
            if (roll < 0.25f)
            {
                yield return StartCoroutine(GuardRoutine(1.2f));
            }
            else if (roll < 0.60f)
            {
                yield return StartCoroutine(StraightJabRoutine(Random.value > 0.5f));
            }
            else if (roll < 0.85f)
            {
                yield return StartCoroutine(WideHookRoutine(Random.value > 0.5f));
            }
            else
            {
                yield return StartCoroutine(MachineGunComboRoutine());
            }
        }
    }

    // 1. GUARD STATE: Enables forearm colliders & pulls arms across Head/Torso
    private IEnumerator GuardRoutine(float duration)
    {
        SetState(AIState.Guarding);
        Vector3 guardL = leftShoulderRest + new Vector3(-0.28f, 0.22f, -0.25f);
        Vector3 guardR = rightShoulderRest + new Vector3(0.28f, 0.22f, -0.25f);

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            leftShoulderPivot.localPosition = Vector3.Lerp(leftShoulderPivot.localPosition, guardL, Time.deltaTime * 14f);
            rightShoulderPivot.localPosition = Vector3.Lerp(rightShoulderPivot.localPosition, guardR, Time.deltaTime * 14f);
            yield return null;
        }
    }

    // 2. STRAIGHT JAB: Disables guard colliders immediately on Telegraphing
    private IEnumerator StraightJabRoutine(bool isLeft)
    {
        Transform shoulder = isLeft ? leftShoulderPivot : rightShoulderPivot;
        Vector3 restPos = isLeft ? leftShoulderRest : rightShoulderRest;
        Renderer fistRend = isLeft ? leftFistRenderer : rightFistRenderer;

        SetState(AIState.Telegraphing);
        Vector3 windupPos = restPos + new Vector3(0f, 0.1f, 0.35f);
        float windupTime = 0.45f;
        float t = 0f;

        while (t < windupTime)
        {
            t += Time.deltaTime;
            shoulder.localPosition = Vector3.Lerp(restPos, windupPos, t / windupTime);
            SetFistColor(fistRend, Mathf.PingPong(t * 14f, 1f) > 0.5f ? brightRed : medRed);
            yield return null;
        }

        SetState(AIState.Attacking);
        SetFistColor(fistRend, brightRed);
        Vector3 strikePos = restPos + new Vector3(isLeft ? -0.2f : 0.2f, 0.05f, -1.15f);

        yield return StartCoroutine(MoveLimb(shoulder, windupPos, strikePos, 0.12f));
        EvaluatePlayerHit(12, isHook: false);
        yield return new WaitForSeconds(0.1f);

        SetFistColor(fistRend, medRed);
        yield return StartCoroutine(MoveLimb(shoulder, strikePos, restPos, 0.25f));
    }

    // 3. WIDE HOOK: Opens torso & head wide during lateral wind-up
    private IEnumerator WideHookRoutine(bool isLeft)
    {
        Transform shoulder = isLeft ? leftShoulderPivot : rightShoulderPivot;
        Vector3 restPos = isLeft ? leftShoulderRest : rightShoulderRest;
        Renderer fistRend = isLeft ? leftFistRenderer : rightFistRenderer;

        SetState(AIState.Telegraphing);
        float sideSign = isLeft ? 1f : -1f;
        Vector3 widePos = restPos + new Vector3(sideSign * 0.65f, 0.15f, 0.2f);
        Quaternion wideRot = Quaternion.Euler(0f, 0f, sideSign * -35f);

        float windupTime = 0.60f;
        float t = 0f;
        while (t  0.4f ? brightRed : medRed);
            yield return null;
        }

        SetState(AIState.Attacking);
        SetFistColor(fistRend, brightRed);
        Vector3 hookImpactPos = restPos + new Vector3(-sideSign * 0.35f, 0.05f, -1.05f);
        Quaternion hookImpactRot = Quaternion.Euler(0f, 0f, sideSign * 25f);

        float strikeTime = 0.16f;
        t = 0f;
        while (t  0.5f;
            SetFistColor(leftFistRenderer, flash ? brightRed : darkRed);
            SetFistColor(rightFistRenderer, !flash ? brightRed : darkRed);
            yield return null;
        }

        SetState(AIState.Attacking);
        int punchCount = 5;
        for (int i = 0; i < punchCount; i++)
        {
            bool isLeft = (i % 2 == 0);
            Transform shoulder = isLeft ? leftShoulderPivot : rightShoulderPivot;
            Vector3 restPos = isLeft ? leftShoulderRest : rightShoulderRest;
            Renderer fistRend = isLeft ? leftFistRenderer : rightFistRenderer;

            SetFistColor(fistRend, brightRed);
            Vector3 burstTarget = restPos + new Vector3(isLeft ? -0.15f : 0.15f, 0f, -1.1f);

            yield return StartCoroutine(MoveLimb(shoulder, restPos, burstTarget, 0.07f));
            EvaluatePlayerHit(6, isHook: false);
            yield return StartCoroutine(MoveLimb(shoulder, burstTarget, restPos, 0.07f));
            SetFistColor(fistRend, medRed);
        }

        yield return new WaitForSeconds(0.25f);
    }

    private void EvaluatePlayerHit(int damage, bool isHook)
    {
        if (player == null) return;

        bool blocked = isHook
            ? (player.IsLeftGuarding && player.IsRightGuarding)
Use code with caution.
: (player.IsLeftGuarding || player.IsRightGuarding);
if (blocked)
Debug.Log("Player blocked opponent strike!");
else
Debug.Log($"Player hit for {damage} damage!");
}
public void TakeDamage(int damage, OpponentPart.PartType hitPart)
{
if (CurrentState == AIState.KnockedDown) return;
if (CurrentState == AIState.Telegraphing)
{
damage = Mathf.RoundToInt(damage * 1.5f);
if (activeRoutine != null) StopCoroutine(activeRoutine);
activeRoutine = StartCoroutine(CounterStunRoutine());
}
currentHealth = Mathf.Max(0, currentHealth - damage);
if (currentHealth == 0)
{
if (activeRoutine != null) StopCoroutine(activeRoutine);
SetState(AIState.KnockedDown);
StartCoroutine(KnockdownRoutine());
}
}
private IEnumerator CounterStunRoutine()
{
SetState(AIState.Stunned);
ResetLimbs();
SetFistColor(leftFistRenderer, darkRed);
SetFistColor(rightFistRenderer, darkRed);
torsoCore.localPosition = torsoRest + new Vector3(0f, 0.1f, 0.35f);
yield return new WaitForSeconds(counterStunDuration);
SetFistColor(leftFistRenderer, medRed);
SetFistColor(rightFistRenderer, medRed);
activeRoutine = StartCoroutine(AILoop());
}
private IEnumerator KnockdownRoutine()
{
float t = 0f;
Vector3 startPos = transform.localPosition;
Vector3 downPos = startPos + new Vector3(0f, -2.5f, 0.8f);
Quaternion downRot = Quaternion.Euler(-45f, 0f, 0f);
while (t < 1f)
{
t += Time.deltaTime * 2f;
transform.localPosition = Vector3.Lerp(startPos, downPos, t);
transform.localRotation = Quaternion.Slerp(Quaternion.identity, downRot, t);
yield return null;
}
}
private IEnumerator MoveLimb(Transform limb, Vector3 from, Vector3 to, float duration)
{
float t = 0f;
while (t < duration)
{
t += Time.deltaTime;
limb.localPosition = Vector3.Lerp(from, to, t / duration);
yield return null;
}
limb.localPosition = to;
}
private void ResetLimbs()
{
leftShoulderPivot.localPosition = leftShoulderRest;
rightShoulderPivot.localPosition = rightShoulderRest;
leftShoulderPivot.localRotation = Quaternion.identity;
rightShoulderPivot.localRotation = Quaternion.identity;
torsoCore.localPosition = torsoRest;
}
private void SetFistColor(Renderer rend, Color c)
{
if (rend != null) rend.material.color = c;
}
}

### 2. Inspector Wiring & Collider Sizing
1.  **Assign Forearm Colliders:** Drag `LeftForearm` and `RightForearm` into the **Left Forearm Collider** and **Right Forearm Collider** slots on `OpponentBrain`. `Awake()` automatically attaches `OpponentPart`, sets `partType = GuardShield`, and disables the colliders at start.
2.  **Z-Depth Priority:** Position `LeftForearm` and `RightForearm` slightly closer to the camera than `Head` and `TorsoCore` (e.g., `Z = -0.35` relative to `OpponentRoot`), and widen their `BoxCollider` bounds slightly (`Size: 0.45, 0.85, 0.45`). When `GuardRoutine` pulls both shoulders inward by `0.28` units, the two forearm colliders overlap directly in front of the head and upper torso, intercepting your player's forward raycast before it can reach the damageable body parts.
3.  **Single-Arm Guard Variation (Optional):** If you want a classic *Teleroboxer* **High Guard vs. Low Guard** split, enable only `leftForearmCollider` during high guards (positioned at head height) and `rightForearmCollider` during low guards (positioned over the torso), leaving the opposite zone open for high/low punch reads.

<FollowUp>
Would you like to add:

* **High Guard vs. Low Guard split logic** so the player has to read whether the opponent's head or torso is open
* **Player dodging & ducking mechanics** (camera sway with invulnerability frames to evade Wide Hooks and Machine-Gun combos)
* **Procedural 1995 Virtual Boy piezo sound effects** (metallic guard clangs, telegraph chirps, and punch impacts)

Let me know which part you want to implement next.
</FollowUp>

1.  **Assign Forearm Colliders:** Drag `LeftForearm` and `RightForearm` into the **Left Forearm Collider** and **Right Forearm Collider** slots on `OpponentBrain`. `Awake()` automatically attaches `OpponentPart`, sets `partType = GuardShield`, and disables the colliders at start.
2.  **Z-Depth Priority:** Position `LeftForearm` and `RightForearm` slightly closer to the camera than `Head` and `TorsoCore` (e.g., `Z = -0.35` relative to `OpponentRoot`), and widen their `BoxCollider` bounds slightly (`Size: 0.45, 0.85, 0.45`). When `GuardRoutine` pulls both shoulders inward by `0.28` units, the two forearm colliders overlap directly in front of the head and upper torso, intercepting your player's forward raycast before it can reach the damageable body parts.
3.  **Single-Arm Guard Variation (Optional):** If you want a classic *Teleroboxer* **High Guard vs. Low Guard** split, enable only `leftForearmCollider` during high guards (positioned at head height) and `rightForearmCollider` during low guards (positioned over the torso), leaving the opposite zone open for high/low punch reads.

<FollowUp>
Would you like to add:

* **High Guard vs. Low Guard split logic** so the player has to read whether the opponent's head or torso is open
* **Player dodging & ducking mechanics** (camera sway with invulnerability frames to evade Wide Hooks and Machine-Gun combos)
* **Procedural 1995 Virtual Boy piezo sound effects** (metallic guard clangs, telegraph chirps, and punch impacts)

To implement High Guard vs. Low Guard split logic, expand AIState in OpponentBrain.cs into GuardingHigh and GuardingLow. Each guard posture positions one forearm directly over its target zone (Head or TorsoCore) with its collider active while leaving the opposite zone exposed for high/low aim reads.

1. High vs. Low Guard Positioning & Reads


Guard State	Active Shield Arm	Protected Zone	Exposed Target	Player Counter
GuardingHigh	LeftForearm raised across head height (Y + 0.45, X - 0.35)	Head	TorsoCore (Body)	Aim Low (S / K + Punch) for a clean body blow
GuardingLow	RightForearm lowered across center torso (Y - 0.15, X + 0.35)	TorsoCore	Head	Aim High (W / I + Punch) for a clean headshot


2. Updated OpponentBrain.cs (High/Low Split Guard Logic)

This update replaces the single Guarding state with GuardingHigh and GuardingLow, toggles only the corresponding forearm collider in SetState(), and highlights the active blocking forearm in bright Virtual Boy red (#FF0000) so the player can read the opening immediately.
csharp
using System.Collections;
using UnityEngine;

public class OpponentBrain : MonoBehaviour
{
    public enum AIState { Idle, GuardingHigh, GuardingLow, Telegraphing, Attacking, Stunned, KnockedDown }
    public AIState CurrentState { get; private set; } = AIState.Idle;

    [Header("Stats")]
    public int maxHealth = 100;
    public int currentHealth;

    [Header("Modular Limb Pivots")]
    public Transform torsoCore;
    public Transform leftShoulderPivot;
    public Transform rightShoulderPivot;
    public Transform leftFist;
    public Transform rightFist;

    [Header("Dynamic Guard Colliders (Forearms)")]
    public Collider leftForearmCollider;   // Covers Head during GuardingHigh
    public Collider rightForearmCollider;  // Covers Torso during GuardingLow

    [Header("Renderers for Red-on-Black Telegraphing")]
    public Renderer leftFistRenderer;
    public Renderer rightFistRenderer;
    public Renderer leftForearmRenderer;
    public Renderer rightForearmRenderer;

    [Header("Virtual Boy 4-Shade Palette")]
    public Color darkRed = new Color(0.33f, 0f, 0f);     // #550000
    public Color medRed = new Color(0.67f, 0f, 0f);      // #AA0000
    public Color brightRed = new Color(1f, 0f, 0f);      // #FF0000

    [Header("Combat Timings")]
    public float decisionInterval = 1.1f;
    public float counterStunDuration = 0.9f;

    [Header("Player Reference")]
    public PlayerFistController player;

    private Vector3 leftShoulderRest;
    private Vector3 rightShoulderRest;
    private Vector3 torsoRest;
    private Coroutine activeRoutine;

    private void Awake()
    {
        SetupGuardPart(leftForearmCollider);
        SetupGuardPart(rightForearmCollider);
    }

    private void SetupGuardPart(Collider col)
    {
        if (col == null) return;

        if (!col.TryGetComponent<OpponentPart>(out var part))
            part = col.gameObject.AddComponent<OpponentPart>();

        part.partType = OpponentPart.PartType.GuardShield;
        part.brain = this;
        col.enabled = false;
    }

    private void Start()
    {
        currentHealth = maxHealth;
        leftShoulderRest = leftShoulderPivot.localPosition;
        rightShoulderRest = rightShoulderPivot.localPosition;
        torsoRest = torsoCore.localPosition;

        SetFistColor(leftFistRenderer, medRed);
        SetFistColor(rightFistRenderer, medRed);

        SetState(AIState.Idle);
        activeRoutine = StartCoroutine(AILoop());
    }

    // Enables only the forearm collider matching the active High or Low guard zone
    private void SetState(AIState newState)
    {
        CurrentState = newState;

        bool guardHigh = (newState == AIState.GuardingHigh);
        bool guardLow = (newState == AIState.GuardingLow);

        if (leftForearmCollider != null) leftForearmCollider.enabled = guardHigh;
        if (rightForearmCollider != null) rightForearmCollider.enabled = guardLow;

        // Highlight active guard forearm in #FF0000; leave unguarded arm at #AA0000
        SetFistColor(leftForearmRenderer, guardHigh ? brightRed : medRed);
        SetFistColor(rightForearmRenderer, guardLow ? brightRed : medRed);
    }

    private IEnumerator AILoop()
    {
        while (currentHealth > 0)
        {
            SetState(AIState.Idle);
            ResetLimbs();

            float elapsed = 0f;
            while (elapsed < decisionInterval)
            {
                elapsed += Time.deltaTime;
                float bob = Mathf.Sin(Time.time * 5f) * 0.05f;
                torsoCore.localPosition = torsoRest + new Vector3(0f, bob, 0f);
                yield return null;
            }

            float roll = Random.value;
            if (roll < 0.35f)
            {
                // Randomly choose High Guard (head covered) or Low Guard (torso covered)
                bool pickHighGuard = Random.value > 0.5f;
                yield return StartCoroutine(SplitGuardRoutine(pickHighGuard, 1.35f));
            }
            else if (roll < 0.65f)
            {
                yield return StartCoroutine(StraightJabRoutine(Random.value > 0.5f));
            }
            else if (roll < 0.85f)
            {
                yield return StartCoroutine(WideHookRoutine(Random.value > 0.5f));
            }
            else
            {
                yield return StartCoroutine(MachineGunComboRoutine());
            }
        }
    }

    // SPLIT GUARD: Protects either Head or Torso while leaving the opposite zone open
    private IEnumerator SplitGuardRoutine(bool guardHigh, float duration)
    {
        SetState(guardHigh ? AIState.GuardingHigh : AIState.GuardingLow);

        Vector3 targetL = guardHigh
            ? leftShoulderRest + new Vector3(-0.35f, 0.45f, -0.30f) // Covers Head
            : leftShoulderRest + new Vector3(0.10f, 0.25f, 0.05f);   // Pulled aside, exposes Head

        Vector3 targetR = guardHigh
            ? rightShoulderRest + new Vector3(-0.10f, -0.10f, 0.05f) // Pulled aside, exposes Torso
            : rightShoulderRest + new Vector3(0.35f, -0.15f, -0.30f); // Covers Torso

        Quaternion rotL = guardHigh ? Quaternion.Euler(0f, 0f, 25f) : Quaternion.identity;
        Quaternion rotR = guardHigh ? Quaternion.identity : Quaternion.Euler(0f, 0f, -25f);

        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            leftShoulderPivot.localPosition = Vector3.Lerp(leftShoulderPivot.localPosition, targetL, Time.deltaTime * 15f);
            rightShoulderPivot.localPosition = Vector3.Lerp(rightShoulderPivot.localPosition, targetR, Time.deltaTime * 15f);
            leftShoulderPivot.localRotation = Quaternion.Slerp(leftShoulderPivot.localRotation, rotL, Time.deltaTime * 15f);
            rightShoulderPivot.localRotation = Quaternion.Slerp(rightShoulderPivot.localRotation, rotR, Time.deltaTime * 15f);
            yield return null;
        }
    }

    private IEnumerator StraightJabRoutine(bool isLeft)
    {
        Transform shoulder = isLeft ? leftShoulderPivot : rightShoulderPivot;
        Vector3 restPos = isLeft ? leftShoulderRest : rightShoulderRest;
        Renderer fistRend = isLeft ? leftFistRenderer : rightFistRenderer;

        SetState(AIState.Telegraphing);
        Vector3 windupPos = restPos + new Vector3(0f, 0.1f, 0.35f);
        float windupTime = 0.45f;
        float t = 0f;

        while (t < windupTime)
        {
            t += Time.deltaTime;
            shoulder.localPosition = Vector3.Lerp(restPos, windupPos, t / windupTime);
            SetFistColor(fistRend, Mathf.PingPong(t * 14f, 1f) > 0.5f ? brightRed : medRed);
            yield return null;
        }

        SetState(AIState.Attacking);
        SetFistColor(fistRend, brightRed);
        Vector3 strikePos = restPos + new Vector3(isLeft ? -0.2f : 0.2f, 0.05f, -1.15f);

        yield return StartCoroutine(MoveLimb(shoulder, windupPos, strikePos, 0.12f));
        EvaluatePlayerHit(12, isHook: false);
        yield return new WaitForSeconds(0.1f);

        SetFistColor(fistRend, medRed);
        yield return StartCoroutine(MoveLimb(shoulder, strikePos, restPos, 0.25f));
    }

    private IEnumerator WideHookRoutine(bool isLeft)
    {
        Transform shoulder = isLeft ? leftShoulderPivot : rightShoulderPivot;
        Vector3 restPos = isLeft ? leftShoulderRest : rightShoulderRest;
        Renderer fistRend = isLeft ? leftFistRenderer : rightFistRenderer;

        SetState(AIState.Telegraphing);
        float sideSign = isLeft ? 1f : -1f;
        Vector3 widePos = restPos + new Vector3(sideSign * 0.65f, 0.15f, 0.2f);
        Quaternion wideRot = Quaternion.Euler(0f, 0f, sideSign * -35f);

        float windupTime = 0.60f;
        float t = 0f;
        while (t  0.4f ? brightRed : medRed);
            yield return null;
        }

        SetState(AIState.Attacking);
        SetFistColor(fistRend, brightRed);
        Vector3 hookImpactPos = restPos + new Vector3(-sideSign * 0.35f, 0.05f, -1.05f);
        Quaternion hookImpactRot = Quaternion.Euler(0f, 0f, sideSign * 25f);

        float strikeTime = 0.16f;
        t = 0f;
        while (t  0.5f;
            SetFistColor(leftFistRenderer, flash ? brightRed : darkRed);
            SetFistColor(rightFistRenderer, !flash ? brightRed : darkRed);
            yield return null;
        }

        SetState(AIState.Attacking);
        int punchCount = 5;
        for (int i = 0; i < punchCount; i++)
        {
            bool isLeft = (i % 2 == 0);
            Transform shoulder = isLeft ? leftShoulderPivot : rightShoulderPivot;
Use code with caution.
Vector3 restPos = isLeft ? leftShoulderRest : rightShoulderRest;
Renderer fistRend = isLeft ? leftFistRenderer : rightFistRenderer;
SetFistColor(fistRend, brightRed);
Vector3 burstTarget = restPos + new Vector3(isLeft ? -0.15f : 0.15f, 0f, -1.1f);
yield return StartCoroutine(MoveLimb(shoulder, restPos, burstTarget, 0.07f));
EvaluatePlayerHit(6, isHook: false);
yield return StartCoroutine(MoveLimb(shoulder, burstTarget, restPos, 0.07f));
SetFistColor(fistRend, medRed);
}
yield return new WaitForSeconds(0.25f);
}
private void EvaluatePlayerHit(int damage, bool isHook)
{
if (player == null) return;
bool blocked = isHook
? (player.IsLeftGuarding && player.IsRightGuarding)
: (player.IsLeftGuarding || player.IsRightGuarding);
if (blocked)
Debug.Log("Player blocked opponent strike!");
else
Debug.Log($"Player hit for {damage} damage!");
}
public void TakeDamage(int damage, OpponentPart.PartType hitPart)
{
if (CurrentState == AIState.KnockedDown) return;
if (CurrentState == AIState.Telegraphing)
{
damage = Mathf.RoundToInt(damage * 1.5f);
if (activeRoutine != null) StopCoroutine(activeRoutine);
activeRoutine = StartCoroutine(CounterStunRoutine());
}
currentHealth = Mathf.Max(0, currentHealth - damage);
if (currentHealth == 0)
{
if (activeRoutine != null) StopCoroutine(activeRoutine);
SetState(AIState.KnockedDown);
StartCoroutine(KnockdownRoutine());
}
}
private IEnumerator CounterStunRoutine()
{
SetState(AIState.Stunned);
ResetLimbs();
SetFistColor(leftFistRenderer, darkRed);
SetFistColor(rightFistRenderer, darkRed);
torsoCore.localPosition = torsoRest + new Vector3(0f, 0.1f, 0.35f);
yield return new WaitForSeconds(counterStunDuration);
SetFistColor(leftFistRenderer, medRed);
SetFistColor(rightFistRenderer, medRed);
activeRoutine = StartCoroutine(AILoop());
}
private IEnumerator KnockdownRoutine()
{
float t = 0f;
Vector3 startPos = transform.localPosition;
Vector3 downPos = startPos + new Vector3(0f, -2.5f, 0.8f);
Quaternion downRot = Quaternion.Euler(-45f, 0f, 0f);
while (t < 1f)
{
t += Time.deltaTime * 2f;
transform.localPosition = Vector3.Lerp(startPos, downPos, t);
transform.localRotation = Quaternion.Slerp(Quaternion.identity, downRot, t);
yield return null;
}
}
private IEnumerator MoveLimb(Transform limb, Vector3 from, Vector3 to, float duration)
{
float t = 0f;
while (t < duration)
{
t += Time.deltaTime;
limb.localPosition = Vector3.Lerp(from, to, t / duration);
yield return null;
}
limb.localPosition = to;
}
private void ResetLimbs()
{
leftShoulderPivot.localPosition = leftShoulderRest;
rightShoulderPivot.localPosition = rightShoulderRest;
leftShoulderPivot.localRotation = Quaternion.identity;
rightShoulderPivot.localRotation = Quaternion.identity;
torsoCore.localPosition = torsoRest;
}
private void SetFistColor(Renderer rend, Color c)
{
if (rend != null) rend.material.color = c;
}
}

### 3. Aligning Player Punch Raycasts with High/Low Zones
To ensure the player can aim around `GuardingHigh` and `GuardingLow` cleanly, update `CheckHitOpponent()` in `PlayerFistController.cs` so the raycast aims slightly upward (`+0.35f` Y) for high jabs (`W` / `I`) and slightly downward (`-0.25f` Y) for body blows (`S` / `K`), matching the exact height separation between `Head` and `TorsoCore`:

```csharp
private void CheckHitOpponent(float verticalAimOffset)
{
    Vector3 aimDir = (transform.forward + Vector3.up * verticalAimOffset).normalized;
    if (Physics.Raycast(transform.position, aimDir, out RaycastHit hit, 3.0f))
    {
        if (hit.collider.TryGetComponent<OpponentPart>(out var part))
        {
            part.ReceiveImpact(10);
        }
    }
}
Would you like to add:
Player dodging & ducking mechanics (camera sway with invulnerability frames to evade Wide Hooks and Machine-Gun combos)Procedural 1995 Virtual Boy piezo sound effects (metallic guard clangs, telegraph chirps, and punch impacts)A URP Red-on-Black 4-shade quantization shader + scanline overlay
Let me know which feature you'd like to build next.

Player dodging & ducking mechanics (camera sway with invulnerability frames to evade Wide Hooks and Machine-Gun combos)

To implement Teleroboxer dodging and ducking in Unity 7, add directional dodge states (Left, Right, Duck) to PlayerFistController.cs that shift and roll the first-person camera while granting a brief invulnerability (i-frame) window and locking out punches during the evade.

1. Dodge & Duck Counter Matrix


Player Evasion	Input	Camera Motion	Attacks Evaded
Dodge Left	A + Left Arrow (or Z)	Shifts X - 0.65, rolls +8° Z for 0.38s	Straight Jabs, Right Wide Hooks (incoming from opponent's right/screen-left)
Dodge Right	D + Right Arrow (or C)	Shifts X + 0.65, rolls -8° Z for 0.38s	Straight Jabs, Left Wide Hooks (incoming from opponent's left/screen-right)
Duck	S + Down Arrow (or X)	Drops Y - 0.45, tilts -6° X for 0.42s	High Straight Jabs, Wide Hooks, and Machine-Gun Combos


2. Updated PlayerFistController.cs (Dodging, Ducking & High/Low Aim)

Attach this to your Main Camera. Because leftFist and rightFist are children of the camera, swaying or ducking the camera naturally carries the player's fists with their viewpoint while tracking active invulnerability frames (IsInvulnerable) and directional evasion (CurrentDodge).
csharp
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerFistController : MonoBehaviour
{
    public enum DodgeDirection { None, Left, Right, Duck }

    [Header("Fist Transforms (Children of Camera)")]
    public Transform leftFist;
    public Transform rightFist;

    [Header("Fist Positions & Reach")]
    public Vector3 leftIdlePos = new Vector3(-0.45f, -0.35f, 0.8f);
    public Vector3 rightIdlePos = new Vector3(0.45f, -0.35f, 0.8f);
    public Vector3 guardOffset = new Vector3(0.22f, 0.25f, -0.1f);
    public float punchReach = 1.4f;
    public float punchSpeed = 14f;

    [Header("Dodge & Duck Settings")]
    public float sideDodgeDistance = 0.65f;
    public float duckDepth = 0.45f;
    public float dodgeDuration = 0.38f;
    public float iFrameRatio = 0.72f; // First 72% of dodge grants invulnerability
    public float dodgeCooldown = 0.20f;

    public bool IsLeftGuarding { get; private set; }
    public bool IsRightGuarding { get; private set; }
    public bool IsInvulnerable { get; private set; }
    public DodgeDirection CurrentDodge { get; private set; } = DodgeDirection.None;

    private bool leftBusy;
    private bool rightBusy;
    private bool isDodging;
    private float nextDodgeTime;

    private Vector3 camRestPos;
    private Quaternion camRestRot;

    private void Start()
    {
        camRestPos = transform.localPosition;
        camRestRot = transform.localRotation;
    }

    private void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        // 1. Check Dodge & Duck Inputs (Dual-D-pad double-tap/chord OR dedicated Z/X/C keys)
        if (!isDodging && !leftBusy && !rightBusy && Time.time >= nextDodgeTime)
        {
            bool dodgeLeft = kb.zKey.wasPressedThisFrame || (kb.aKey.isPressed && kb.leftArrowKey.wasPressedThisFrame) || (kb.leftArrowKey.isPressed && kb.aKey.wasPressedThisFrame);
            bool dodgeRight = kb.cKey.wasPressedThisFrame || (kb.dKey.isPressed && kb.rightArrowKey.wasPressedThisFrame) || (kb.rightArrowKey.isPressed && kb.dKey.wasPressedThisFrame);
            bool duck = kb.xKey.wasPressedThisFrame || (kb.sKey.isPressed && kb.downArrowKey.wasPressedThisFrame) || (kb.downArrowKey.isPressed && kb.sKey.wasPressedThisFrame);

            if (dodgeLeft)
            {
                StartCoroutine(DodgeRoutine(DodgeDirection.Left));
                return;
            }
            if (dodgeRight)
            {
                StartCoroutine(DodgeRoutine(DodgeDirection.Right));
                return;
            }
            if (duck)
            {
                StartCoroutine(DodgeRoutine(DodgeDirection.Duck));
                return;
            }
        }

        // Disable guarding and punching while actively dodging
        if (isDodging)
        {
            IsLeftGuarding = false;
            IsRightGuarding = false;
            return;
        }

        // 2. Guard States (Left Shift / Right Shift)
        IsLeftGuarding = kb.leftShiftKey.isPressed && !leftBusy;
        IsRightGuarding = kb.rightShiftKey.isPressed && !rightBusy;

        if (!leftBusy)
        {
            Vector3 targetL = IsLeftGuarding ? leftIdlePos + guardOffset : leftIdlePos;
            leftFist.localPosition = Vector3.Lerp(leftFist.localPosition, targetL, Time.deltaTime * 15f);
        }

        if (!rightBusy)
        {
            Vector3 targetR = IsRightGuarding
                ? rightIdlePos + new Vector3(-guardOffset.x, guardOffset.y, guardOffset.z)
                : rightIdlePos;
            rightFist.localPosition = Vector3.Lerp(rightFist.localPosition, targetR, Time.deltaTime * 15f);
        }

        // 3. High / Mid / Low Punch Aiming & Execution
        float leftAimY = kb.wKey.isPressed ? 0.35f : (kb.sKey.isPressed ? -0.25f : 0.05f);
        float rightAimY = kb.upArrowKey.isPressed ? 0.35f : (kb.downArrowKey.isPressed ? -0.25f : 0.05f);

        if (kb.qKey.wasPressedThisFrame && !leftBusy)
            StartCoroutine(ThrowPunch(leftFist, leftIdlePos, leftAimY, true));

        if (kb.eKey.wasPressedThisFrame && !rightBusy)
            StartCoroutine(ThrowPunch(rightFist, rightIdlePos, rightAimY, false));
    }

    private IEnumerator DodgeRoutine(DodgeDirection dir)
    {
        isDodging = true;
        IsInvulnerable = true;
        CurrentDodge = dir;

        Vector3 targetOffset = Vector3.zero;
        Quaternion targetRot = camRestRot;

        switch (dir)
        {
            case DodgeDirection.Left:
                targetOffset = new Vector3(-sideDodgeDistance, -0.05f, 0f);
                targetRot = camRestRot * Quaternion.Euler(0f, 0f, 8f);
                break;
            case DodgeDirection.Right:
                targetOffset = new Vector3(sideDodgeDistance, -0.05f, 0f);
                targetRot = camRestRot * Quaternion.Euler(0f, 0f, -8f);
                break;
            case DodgeDirection.Duck:
                targetOffset = new Vector3(0f, -duckDepth, -0.15f);
                targetRot = camRestRot * Quaternion.Euler(-6f, 0f, 0f);
                break;
        }

        // Pull fists slightly defensive during evasion
        leftFist.localPosition = leftIdlePos + new Vector3(0.08f, 0.12f, -0.05f);
        rightFist.localPosition = rightIdlePos + new Vector3(-0.08f, 0.12f, -0.05f);

        float elapsed = 0f;
        float halfDuration = dodgeDuration * 0.45f;
        float holdDuration = dodgeDuration * 0.25f;
        float returnDuration = dodgeDuration * 0.30f;

        // Snap out into dodge/duck pose
        while (elapsed < halfDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / halfDuration;
            transform.localPosition = Vector3.Lerp(camRestPos, camRestPos + targetOffset, t);
            transform.localRotation = Quaternion.Slerp(camRestRot, targetRot, t);
            yield return null;
        }

        // Hold peak evasion pose; expire i-frames near the end of the hold
        float totalTimer = halfDuration;
        float holdTimer = 0f;
        while (holdTimer < holdDuration)
        {
            holdTimer += Time.deltaTime;
            totalTimer += Time.deltaTime;
            if (totalTimer >= dodgeDuration * iFrameRatio)
                IsInvulnerable = false;
            yield return null;
        }

        // Recovery frames (vulnerable if dodged too early)
        IsInvulnerable = false;
        float retTimer = 0f;
        while (retTimer < returnDuration)
        {
            retTimer += Time.deltaTime;
            float t = retTimer / returnDuration;
            transform.localPosition = Vector3.Lerp(camRestPos + targetOffset, camRestPos, t);
            transform.localRotation = Quaternion.Slerp(targetRot, camRestRot, t);
            yield return null;
        }

        transform.localPosition = camRestPos;
        transform.localRotation = camRestRot;
        CurrentDodge = DodgeDirection.None;
        isDodging = false;
        nextDodgeTime = Time.time + dodgeCooldown;
    }

    private IEnumerator ThrowPunch(Transform fist, Vector3 origin, float verticalAimOffset, bool isLeft)
    {
        if (isLeft) leftBusy = true; else rightBusy = true;

        Vector3 strikeTarget = new Vector3(0f, origin.y + verticalAimOffset, origin.z + punchReach);

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime * punchSpeed;
            fist.localPosition = Vector3.Lerp(origin, strikeTarget, t);
            yield return null;
        }

        CheckHitOpponent(verticalAimOffset);

        t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime * (punchSpeed * 0.8f);
            fist.localPosition = Vector3.Lerp(strikeTarget, origin, t);
            yield return null;
        }

        if (isLeft) leftBusy = false; else rightBusy = false;
    }

    private void CheckHitOpponent(float verticalAimOffset)
    {
        Vector3 aimDir = (transform.forward + Vector3.up * verticalAimOffset).normalized;
        if (Physics.Raycast(transform.position, aimDir, out RaycastHit hit, 3.0f))
        {
            if (hit.collider.TryGetComponent<OpponentPart>(out var part))
            {
                part.ReceiveImpact(10);
            }
        }
    }
}
Use code with caution.

3. Updating OpponentBrain.cs to Check Dodges & Ducks

Update EvaluatePlayerHit (and pass the attacking hand isLeft from StraightJabRoutine, WideHookRoutine, and MachineGunComboRoutine) so OpponentBrain checks player.IsInvulnerable and directional evasion before checking guards:
csharp
private void EvaluatePlayerHit(int damage, bool isHook, bool opponentLeftHand)
{
    if (player == null) return;

    // 1. Check Invulnerability Frames & Directional Evasion
    if (player.IsInvulnerable)
    {
        // Duck evades all high/horizontal strikes (Jabs, Wide Hooks, Machine-Gun combos)
        if (player.CurrentDodge == PlayerFistController.DodgeDirection.Duck)
        {
            Debug.Log("Player ducked under the attack!");
            return;
        }

        // Straight Jabs & Machine-Gun combos are evaded by dodging either Left or Right
        if (!isHook && (player.CurrentDodge == PlayerFistController.DodgeDirection.Left ||
                        player.CurrentDodge == PlayerFistController.DodgeDirection.Right))
        {
            Debug.Log("Player side-stepped the straight strike!");
            return;
        }

        // Wide Hooks sweep horizontally: dodge away from the incoming fist (or duck)
        // Opponent's Left arm swings from screen-right -> screen-left, so dodge Right (or Duck)
        bool evadedHook = (opponentLeftHand && player.CurrentDodge == PlayerFistController.DodgeDirection.Right) ||
                          (!opponentLeftHand && player.CurrentDodge == PlayerFistController.DodgeDirection.Left);

        if (isHook && evadedHook)
        {
            Debug.Log("Player evaded the Wide Hook!");
            return;
        }
    }

    // 2. Fallback to Active Guard Check if not evaded
    bool blocked = isHook
        ? (player.IsLeftGuarding && player.IsRightGuarding)
        : (player.IsLeftGuarding || player.IsRightGuarding);

    if (blocked)
        Debug.Log("Player blocked opponent strike!");
    else
        Debug.Log($"Player hit for {damage} damage!");
}
Use code with caution.

4. Tuning Feel & Risk/Reward

• Anti-Spam Recovery Window: Because IsInvulnerable turns off at 72% (iFrameRatio = 0.72f) of dodgeDuration, dodging too early against a 0.60s Wide Hook leaves the player exposed during the camera return frames.
• Counter-Punch Window After Evade: As soon as DodgeRoutine finishes (0.38s), the opponent is still in their post-strike recovery frames (0.25s), letting the player immediately fire a clean headshot or body blow before the opponent's forearm guard colliders re-enable.
Would you like to add:
A URP Red-on-Black 4-shade quantization shader + scanline overlayProcedural 1995 Virtual Boy piezo sound effects (whooshes on dodge, metallic guard clangs, telegraph chirps, and punch impacts)HUD health bars, round timer, and 10-count knockdown UI in Virtual Boy red-on-black?

A URP Red-on-Black 4-shade quantization shader + scanline overlay

To enforce the authentic 1995 Virtual Boy red-on-black hardware look across your entire Unity 7 URP scene—including 3D lighting, particle sparks, and UI—use a full-screen post-processing shader that quantizes scene luminance into four exact red intensities (#000000, #550000, #AA0000, #FF0000) and applies oscillating LED horizontal scanlines.

1. URP Full-Screen Shader (VirtualBoyQuantize.shader)

Create a new shader file named VirtualBoyQuantize.shader. It reads the camera color buffer via _BlitTexture (standard for Unity URP FullScreenPassRendererFeature), computes perceptual luminance, snaps it into 4 discrete bands, and applies an adjustable horizontal scanline mask.
hlsl
Shader "Custom/URP/VirtualBoyQuantize"
{
    Properties
    {
        _ScanlineDensity ("Scanline Count (Vertical)", Float) = 224.0
        _ScanlineIntensity ("Scanline Darkening", Range(0.0, 1.0)) = 0.28
        _Threshold1 ("Black -> Dark Red Cutoff", Range(0.0, 1.0)) = 0.08
        _Threshold2 ("Dark Red -> Med Red Cutoff", Range(0.0, 1.0)) = 0.35
        _Threshold3 ("Med Red -> Bright Red Cutoff", Range(0.0, 1.0)) = 0.70
        _DitherStrength ("Subtle Ordered Dither", Range(0.0, 0.15)) = 0.03
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        ZWrite Off
        Cull Off
        ZTest Always

        Pass
        {
            Name "VirtualBoyQuantizePass"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _ScanlineDensity;
            float _ScanlineIntensity;
            float _Threshold1;
            float _Threshold2;
            float _Threshold3;
            float _DitherStrength;

            // 4x4 Bayer matrix for optional retro shading transitions
            float Bayer4x4(float2 pixelPos)
            {
                int x = int(fmod(pixelPos.x, 4.0));
                int y = int(fmod(pixelPos.y, 4.0));
                int index = y * 4 + x;

                const float bayer[16] = {
                     0.0/16.0,  8.0/16.0,  2.0/16.0, 10.0/16.0,
                    12.0/16.0,  4.0/16.0, 14.0/16.0,  6.0/16.0,
                     3.0/16.0, 11.0/16.0,  1.0/16.0,  9.0/16.0,
                    15.0/16.0,  7.0/16.0, 13.0/16.0,  5.0/16.0
                };
                return bayer[index] - 0.5;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.texcoord;
                half4 srcColor = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);

                // Compute luminance (using max channel + luma so pure red materials retain full brightness)
                float luma = max(srcColor.r, dot(srcColor.rgb, float3(0.299, 0.587, 0.114)));

                // Apply subtle ordered dither before snapping to 4 Virtual Boy shades
                float2 screenPixel = uv * _ScreenParams.xy;
                luma += Bayer4x4(screenPixel) * _DitherStrength;

                // Quantize into the exact 4 Virtual Boy hardware red shades:
                // #000000 (0.0), #550000 (0.333), #AA0000 (0.667), #FF0000 (1.0)
                float redShade = 0.0;
                if (luma >= _Threshold3)
                    redShade = 1.0;       // #FF0000 (Bright Red)
                else if (luma >= _Threshold2)
                    redShade = 0.6667;    // #AA0000 (Medium Red)
                else if (luma >= _Threshold1)
                    redShade = 0.3333;    // #550000 (Dark Red)
                else
                    redShade = 0.0;       // #000000 (Void Black)

                // Horizontal LED scanline modulation (224 lines matches original 384x224 VB resolution)
                float scanWave = sin(uv.y * _ScanlineDensity * PI * 2.0);
                float scanMask = lerp(1.0, 1.0 - _ScanlineIntensity, scanWave * 0.5 + 0.5);

                // Output strictly on the Red channel with pure zero Green and Blue
                return half4(redShade * scanMask, 0.0, 0.0, 1.0);
            }
            ENDHLSL
        }
    }
}
Use code with caution.

2. Setting Up the URP Renderer Feature

Follow these steps to wire the shader into your active Universal Renderer without needing custom C# render passes:
1. Create the Material: Right-click VirtualBoyQuantize.shader in the Project window -> Create > Material, and name it MAT_VirtualBoyPost.
2. Locate Your URP Renderer: Select your active Universal Renderer Data asset (usually Assets/Settings/PC_Renderer.asset or URP-HighFidelity-Renderer.asset).
3. Add Full Screen Pass: Click Add Renderer Feature -> Full Screen Pass Renderer Feature.
4. Configure the Pass:
	• Name: VirtualBoyRedOnBlack
	• Injection Point: After Rendering Post Processing (set to Before Rendering Post Processing if you want Screen Space UI Canvas elements to bypass the scanline pass, or leave After to quantize everything uniformly).
	• Requirements: Check Color.
	• Pass Material: Assign MAT_VirtualBoyPost.

3. Optional Runtime Pulse & Hit-Flash Controller (VirtualBoyDisplayController.cs)

Attach this helper script to your Main Camera or an empty DisplayManager object to flash the screen or boost scanline intensity when the player lands a heavy counter-hit or takes damage.
csharp
using System.Collections;
using UnityEngine;

public class VirtualBoyDisplayController : MonoBehaviour
{
    [Header("Assign MAT_VirtualBoyPost")]
    public Material virtualBoyMaterial;

    [Header("Default Calibration")]
    public float normalThreshold1 = 0.08f;
    public float normalThreshold2 = 0.35f;
    public float normalThreshold3 = 0.70f;
    public float normalScanlineIntensity = 0.28f;

    private static readonly int Threshold1ID = Shader.PropertyToID("_Threshold1");
    private static readonly int Threshold2ID = Shader.PropertyToID("_Threshold2");
    private static readonly int Threshold3ID = Shader.PropertyToID("_Threshold3");
    private static readonly int ScanlineIntensityID = Shader.PropertyToID("_ScanlineIntensity");

    private void Start()
    {
        ResetDisplay();
    }

    public void ResetDisplay()
    {
        if (virtualBoyMaterial == null) return;
        virtualBoyMaterial.SetFloat(Threshold1ID, normalThreshold1);
        virtualBoyMaterial.SetFloat(Threshold2ID, normalThreshold2);
        virtualBoyMaterial.SetFloat(Threshold3ID, normalThreshold3);
        virtualBoyMaterial.SetFloat(ScanlineIntensityID, normalScanlineIntensity);
    }

    // Call when landing a Counter-Hit or taking a clean punch
    public void TriggerImpactFlash(float duration = 0.09f)
    {
        if (virtualBoyMaterial != null)
            StartCoroutine(ImpactFlashRoutine(duration));
    }

    private IEnumerator ImpactFlashRoutine(float duration)
    {
        // Push thresholds down so midtones flare into #FF0000
        virtualBoyMaterial.SetFloat(Threshold1ID, 0.01f);
        virtualBoyMaterial.SetFloat(Threshold2ID, 0.05f);
        virtualBoyMaterial.SetFloat(Threshold3ID, 0.15f);

        yield return new WaitForSecondsRealtime(duration);

        ResetDisplay();
    }

    private void OnDestroy()
    {
        ResetDisplay();
    }
}
Use code with caution.

4. Lighting & Material Tips for Crisp 4-Shade Separation

• Directional Light Angle: Place a single white Directional Light slightly above and behind the camera (Rotation: 25, 15, 0) so the front-facing facets of your opponent's robot limbs hit #FF0000, angled bevels drop into #AA0000, recessed joints fall into #550000, and the arena backdrop stays pure #000000.
• Rim Highlights: Because the shader reads luminance before converting to red, standard white or gray metallic/lit materials map cleanly across all four shades without needing custom red textures on every mesh.
Would you like to add:
Procedural 1995 Virtual Boy piezo sound effects (telegraph chirps, metallic guard clangs, dodge whooshes, and punch impacts)HUD health bars, round timer, and 10-count knockdown UI styled in the same 4-shade red-on-black paletteWireframe arena ring ropes & crowd background that scroll with the player's dodge sway?

Procedural 1995 Virtual Boy piezo sound effects (telegraph chirps, metallic guard clangs, dodge whooshes, and punch impacts)

To replicate the 1995 Virtual Boy sound chip (the Nintendo VSU-VUE, which used 5 wavetable channels and 1 LFSR noise channel rather than standard PCM samples), attach a procedural AudioClip.Create synthesizer to your scene. Generating the clips into memory once at startup avoids OnAudioFilterRead threading overhead and gives you crisp, zero-latency arcade sound effects.

1. Virtual Boy VSU Procedural Sound Effects (VirtualBoyAudio.cs)

Attach this script to an empty AudioManager GameObject (it automatically creates its own AudioSource). It synthesizes six authentic retro effects using VSU-style 12.5%/25% pulse waves, FM metallic clangs, and 15-bit LFSR noise bursts.
csharp
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class VirtualBoyAudio : MonoBehaviour
{
    public static VirtualBoyAudio Instance { get; private set; }

    [Header("Master Volume")]
    [Range(0f, 1f)] public float masterVolume = 0.65f;

    private AudioSource sfxSource;
    private readonly Dictionary<string, AudioClip> clipCache = new Dictionary<string, AudioClip>();
    private const int SampleRate = 44100;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        sfxSource = GetComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f; // Pure 2D arcade audio

        PrebakeAllSounds();
    }

    private void PrebakeAllSounds()
    {
        clipCache["TelegraphChirp"] = GenerateTelegraphChirp();
        clipCache["MachineGunCharge"] = GenerateMachineGunCharge();
        clipCache["GuardClang"] = GenerateGuardClang();
        clipCache["DodgeWhoosh"] = GenerateDodgeWhoosh();
        clipCache["PunchImpact"] = GeneratePunchImpact();
        clipCache["CounterHit"] = GenerateCounterHit();
    }

    // Public Trigger Methods
    public void PlayTelegraphChirp() => PlayClip("TelegraphChirp", 0.85f);
    public void PlayMachineGunCharge() => PlayClip("MachineGunCharge", 0.90f);
    public void PlayGuardClang() => PlayClip("GuardClang", 0.95f);
    public void PlayDodgeWhoosh() => PlayClip("DodgeWhoosh", 0.75f);
    public void PlayPunchImpact() => PlayClip("PunchImpact", 1.0f);
    public void PlayCounterHit() => PlayClip("CounterHit", 1.0f);

    private void PlayClip(string key, float volumeScale)
    {
        if (clipCache.TryGetValue(key, out AudioClip clip))
        {
            sfxSource.PlayOneShot(clip, masterVolume * volumeScale);
        }
    }

    // 1. TELEGRAPH CHIRP: Rapid dual-step 12.5% narrow pulse arpeggio (880Hz -> 1320Hz -> 1760Hz)
    private AudioClip GenerateTelegraphChirp()
    {
        float duration = 0.14f;
        int samples = Mathf.CeilToInt(SampleRate * duration);
        float[] data = new float[samples];
        float phase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float freq = t < 0.33f ? 880f : (t < 0.66f ? 1318.5f : 1760f);
            phase += freq / SampleRate;
            if (phase >= 1f) phase -= 1f;

            // 12.5% duty cycle pulse wave (authentic VSU narrow reed/piezo timbre)
            float wave = phase < 0.125f ? 1f : -1f;
            float env = 1f - Mathf.Pow(t, 2f);
            data[i] = QuantizeVSU(wave * env * 0.6f);
        }

        return CreateClip("VB_TelegraphChirp", data);
    }

    // 2. MACHINE-GUN CHARGE: Rising rapid square-wave strobe sweep
    private AudioClip GenerateMachineGunCharge()
    {
        float duration = 0.65f;
        int samples = Mathf.CeilToInt(SampleRate * duration);
        float[] data = new float[samples];
        float phase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float baseFreq = Mathf.Lerp(320f, 1150f, t);
            float tremolo = Mathf.Sin(t * Mathf.PI * 28f) > 0f ? 1f : 0.15f;

            phase += baseFreq / SampleRate;
            if (phase >= 1f) phase -= 1f;

            float wave = phase < 0.25f ? 1f : -1f;
            data[i] = QuantizeVSU(wave * tremolo * 0.55f);
        }

        return CreateClip("VB_MachineGunCharge", data);
    }

    // 3. METALLIC GUARD CLANG: Non-harmonic FM ring + short LFSR noise transient
    private AudioClip GenerateGuardClang()
    {
        float duration = 0.22f;
        int samples = Mathf.CeilToInt(SampleRate * duration);
        float[] data = new float[samples];
        uint lfsr = 0x7FFF;

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float time = (float)i / SampleRate;

            // Metallic inharmonic ratio (1 : 1.414 : 2.756)
            float carrier = Mathf.Sin(2f * Mathf.PI * 640f * time + Mathf.Sin(2f * Mathf.PI * 905f * time) * 2.5f);
            float highPing = Mathf.Sin(2f * Mathf.PI * 1764f * time) * 0.45f;

            // Crisp 25ms noise burst on initial shield contact
            float noise = 0f;
            if (t < 0.12f)
            {
                if (i % 4 == 0) lfsr = StepLFSR(lfsr);
                noise = ((lfsr & 1) == 1 ? 1f : -1f) * (1f - (t / 0.12f)) * 0.6f;
            }

            float env = Mathf.Exp(-t * 14f);
            data[i] = QuantizeVSU((carrier * 0.6f + highPing + noise) * env);
        }

        return CreateClip("VB_GuardClang", data);
    }

    // 4. DODGE WHOOSH: Band-swept LFSR noise burst with fast attack/decay
    private AudioClip GenerateDodgeWhoosh()
    {
        float duration = 0.24f;
        int samples = Mathf.CeilToInt(SampleRate * duration);
        float[] data = new float[samples];
        uint lfsr = 0x5A3C;
        float filtered = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            // Step LFSR slower at start/end, faster at peak movement for wind-rush pitch curve
            int divider = Mathf.RoundToInt(Mathf.Lerp(10f, 3f, Mathf.Sin(t * Mathf.PI)));
            if (i % Mathf.Max(1, divider) == 0) lfsr = StepLFSR(lfsr);

            float rawNoise = (lfsr & 1) == 1 ? 1f : -1f;
            float cutoff = Mathf.Lerp(0.08f, 0.35f, Mathf.Sin(t * Mathf.PI));
            filtered += (rawNoise - filtered) * cutoff;

            float env = Mathf.Sin(t * Mathf.PI); // Smooth swell
            data[i] = QuantizeVSU(filtered * env * 0.85f);
        }

        return CreateClip("VB_DodgeWhoosh", data);
    }

    // 5. PUNCH IMPACT: Heavy VSU square-wave pitch drop (180Hz -> 38Hz) + crunch noise
    private AudioClip GeneratePunchImpact()
    {
        float duration = 0.20f;
        int samples = Mathf.CeilToInt(SampleRate * duration);
        float[] data = new float[samples];
        float phase = 0f;
        uint lfsr = 0x4B1D;

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            // Rapid exponential bass drop for heavy robotic thud
            float freq = Mathf.Lerp(190f, 36f, Mathf.Pow(t, 0.35f));
            phase += freq / SampleRate;
            if (phase >= 1f) phase -= 1f;

            float bassSquare = phase < 0.5f ? 1f : -1f;

            if (i % 6 == 0) lfsr = StepLFSR(lfsr);
            float crunch = ((lfsr & 1) == 1 ? 1f : -1f) * Mathf.Exp(-t * 22f) * 0.65f;

            float env = Mathf.Exp(-t * 11f);
            data[i] = QuantizeVSU((bassSquare * 0.8f + crunch) * env);
        }

        return CreateClip("VB_PunchImpact", data);
    }

    // 6. COUNTER-HIT: Heavy punch thud followed by a crisp high-voltage stun chime
    private AudioClip GenerateCounterHit()
    {
        float duration = 0.32f;
        int samples = Mathf.CeilToInt(SampleRate * duration);
        float[] data = new float[samples];
        float bassPhase = 0f;
        float chimePhase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float bassFreq = Mathf.Lerp(220f, 40f, Mathf.Pow(t, 0.3f));
            bassPhase += bassFreq / SampleRate;
            if (bassPhase >= 1f) bassPhase -= 1f;
            float bass = (bassPhase < 0.5f ? 1f : -1f) * Mathf.Exp(-t * 12f);

            // High-pitched stun ring kicks in after 40ms
            float chime = 0f;
            if (t > 0.12f)
            {
                float ct = (t - 0.12f) / 0.88f;
                float chimeFreq = ct < 0.5f ? 1046.5f : 1567.98f; // C6 -> G6
                chimePhase += chimeFreq / SampleRate;
                if (chimePhase >= 1f) chimePhase -= 1f;
                chime = (chimePhase < 0.25f ? 1f : -1f) * (1f - ct) * 0.55f;
            }

            data[i] = QuantizeVSU(bass * 0.8f + chime);
        }

        return CreateClip("VB_CounterHit", data);
    }

    // Simulates the Virtual Boy VSU 6-bit (64-step) DAC quantization
    private float QuantizeVSU(float sample)
    {
        float clamped = Mathf.Clamp(sample, -1f, 1f);
        return Mathf.Round(clamped * 32f) / 32f;
    }

    // 15-bit Linear Feedback Shift Register for authentic Nintendo VSU noise
    private uint StepLFSR(uint state)
    {
        uint bit = ((state >> 0) ^ (state >> 1)) & 1u;
        return (state >> 1) | (bit << 14);
    }

    private AudioClip CreateClip(string clipName, float[] samples)
    {
        AudioClip clip = AudioClip.Create(clipName, samples.Length, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}

Use code with caution.

2. Where to Trigger Each Sound in Your Existing Scripts


Event	Script & Method	Call to Add
Opponent winds up Jab / Hook	OpponentBrain.StraightJabRoutine & WideHookRoutine (at SetState(AIState.Telegraphing))	VirtualBoyAudio.Instance?.PlayTelegraphChirp();
Opponent charges Machine-Gun	OpponentBrain.MachineGunComboRoutine (at SetState(AIState.Telegraphing))	VirtualBoyAudio.Instance?.PlayMachineGunCharge();
Punch hits GuardShield or player blocks	OpponentPart.ReceiveImpact (partType == GuardShield) & OpponentBrain.EvaluatePlayerHit (if (blocked))	VirtualBoyAudio.Instance?.PlayGuardClang();
Player dodges or ducks	PlayerFistController.DodgeRoutine (start of coroutine)	VirtualBoyAudio.Instance?.PlayDodgeWhoosh();
Clean punch lands on Head/Torso	OpponentPart.ReceiveImpact (standard hit) & OpponentBrain.EvaluatePlayerHit (unblocked hit)	VirtualBoyAudio.Instance?.PlayPunchImpact();
Player interrupts opponent telegraph	OpponentBrain.TakeDamage (inside if (CurrentState == AIState.Telegraphing))	VirtualBoyAudio.Instance?.PlayCounterHit();

Would you like to add:
HUD health bars, round timer, and 10-count knockdown UI styled in the same 4-shade red-on-black paletteWireframe arena ring ropes & crowd background that shift with the player's dodge swayHit-stop freeze frames & 1-pixel #FF0000 spark bursts on punch impacts?

HUD health bars, round timer, and 10-count knockdown UI styled in the same 4-shade red-on-black palette

To complete your Teleroboxer match loop in Unity 7, add a procedural UI Toolkit (UIDocument) HUD that renders crisp 1-pixel borders, segmented health bars, a 60-second round clock (matching the original's five one-minute rounds), and a flashing 10-count knockdown overlay strictly in the 4-shade Virtual Boy red-on-black palette (#000000, #550000, #AA0000, #FF0000).

1. Virtual Boy HUD & 10-Count Manager (TeleroboxerHUD.cs)

Attach this script to a GameObject with a UI Document (GameObject > UI Toolkit > UI Document) assigned to a PanelSettings asset (Scale With Screen Size, reference resolution 384x224 for authentic Virtual Boy pixel crispness). It builds the entire HUD programmatically without needing external .uxml or .uss files.
csharp
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(UIDocument))]
public class TeleroboxerHUD : MonoBehaviour
{
    public static TeleroboxerHUD Instance { get; private set; }

    [Header("Match Settings")]
    public int maxRounds = 5;
    public float roundDuration = 60f; // Authentic 1-minute Virtual Boy rounds
    public string playerName = "HARRY";
    public string opponentName = "BAMSHAM";

    [Header("Combat References")]
    public OpponentBrain opponent;

    // Exact 4-Shade Virtual Boy Palette
    private static readonly Color VBBlack = Color.black;                        // #000000
    private static readonly Color VBDarkRed = new Color(0.333f, 0f, 0f, 1f);    // #550000
    private static readonly Color VBMedRed = new Color(0.667f, 0f, 0f, 1f);     // #AA0000
    private static readonly Color VBBrightRed = new Color(1f, 0f, 0f, 1f);      // #FF0000

    private VisualElement playerHealthFill;
    private VisualElement opponentHealthFill;
    private Label roundLabel;
    private Label timerLabel;
    private VisualElement knockdownOverlay;
    private Label knockdownTitleLabel;
    private Label knockdownCountLabel;

    private int currentRound = 1;
    private float timeRemaining;
    private bool matchActive;
    private bool knockdownInProgress;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        BuildHUD();
    }

    private void Start()
    {
        timeRemaining = roundDuration;
        matchActive = true;
        UpdatePlayerHealth(100, 100);
        UpdateOpponentHealth(100, 100);
    }

    private void Update()
    {
        if (!matchActive || knockdownInProgress) return;

        timeRemaining = Mathf.Max(0f, timeRemaining - Time.deltaTime);
        int seconds = Mathf.CeilToInt(timeRemaining);
        timerLabel.text = $"{seconds / 60}:{seconds % 60:00}";

        // Flash timer in Bright Red under 10 seconds
        timerLabel.style.color = seconds <= 10 && (Time.time % 0.5f < 0.25f) ? VBBrightRed : VBMedRed;

        if (timeRemaining <= 0f)
        {
            AdvanceRound();
        }
    }

    private void BuildHUD()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;
        root.Clear();
        root.style.flexGrow = 1;
        root.style.justifyContent = Justify.SpaceBetween;
        root.style.paddingLeft = 12;
        root.style.paddingRight = 12;
        root.style.paddingTop = 8;
        root.style.paddingBottom = 8;

        // --- TOP BAR: Player Bar | Round & Clock | Opponent Bar ---
        var topBar = new VisualElement();
        topBar.style.flexDirection = FlexDirection.Row;
        topBar.style.justifyContent = Justify.SpaceBetween;
        topBar.style.alignItems = Align.FlexStart;
        root.Add(topBar);

        playerHealthFill = CreateHealthGauge(topBar, playerName, alignRight: false);

        // Center Clock & Round Box
        var clockBox = new VisualElement();
        clockBox.style.alignItems = Align.Center;
        clockBox.style.backgroundColor = VBBlack;
        SetBorder(clockBox, VBDarkRed, 1);
        clockBox.style.paddingLeft = 8;
        clockBox.style.paddingRight = 8;
        clockBox.style.paddingTop = 2;
        clockBox.style.paddingBottom = 2;
        topBar.Add(clockBox);

        roundLabel = CreateVBLabel($"RND {currentRound}", 10, VBBrightRed);
        timerLabel = CreateVBLabel("1:00", 16, VBMedRed);
        clockBox.Add(roundLabel);
        clockBox.Add(timerLabel);

        opponentHealthFill = CreateHealthGauge(topBar, opponentName, alignRight: true);

        // --- CENTER KNOCKDOWN 10-COUNT OVERLAY ---
        knockdownOverlay = new VisualElement();
        knockdownOverlay.style.position = Position.Absolute;
        knockdownOverlay.style.left = Length.Percent(20);
        knockdownOverlay.style.right = Length.Percent(20);
        knockdownOverlay.style.top = Length.Percent(32);
        knockdownOverlay.style.backgroundColor = VBBlack;
        SetBorder(knockdownOverlay, VBBrightRed, 2);
        knockdownOverlay.style.alignItems = Align.Center;
        knockdownOverlay.style.paddingTop = 10;
        knockdownOverlay.style.paddingBottom = 10;
        knockdownOverlay.style.display = DisplayStyle.None;
        root.Add(knockdownOverlay);

        knockdownTitleLabel = CreateVBLabel("DOWN!", 14, VBMedRed);
        knockdownCountLabel = CreateVBLabel("1", 34, VBBrightRed);
        knockdownCountLabel.style.marginTop = 4;
        knockdownOverlay.Add(knockdownTitleLabel);
        knockdownOverlay.Add(knockdownCountLabel);
    }

    private VisualElement CreateHealthGauge(VisualElement parent, string fighterName, bool alignRight)
    {
        var container = new VisualElement();
        container.style.width = Length.Percent(36);
        container.style.alignItems = alignRight ? Align.FlexEnd : Align.FlexStart;
        parent.Add(container);

        var nameLabel = CreateVBLabel(fighterName, 11, VBBrightRed);
        nameLabel.style.marginBottom = 2;
        container.Add(nameLabel);

        var frame = new VisualElement();
        frame.style.width = Length.Percent(100);
        frame.style.height = 12;
        frame.style.backgroundColor = VBDarkRed;
        SetBorder(frame, VBBrightRed, 1);
        frame.style.flexDirection = alignRight ? FlexDirection.RowReverse : FlexDirection.Row;
        container.Add(frame);

        var fill = new VisualElement();
        fill.style.width = Length.Percent(100);
        fill.style.height = Length.Percent(100);
        fill.style.backgroundColor = VBBrightRed;
        frame.Add(fill);

        return fill;
    }

    private Label CreateVBLabel(string text, int fontSize, Color color)
    {
        var label = new Label(text);
        label.style.fontSize = fontSize;
        label.style.color = color;
        label.style.unityFontStyleAndWeight = FontStyle.Bold;
        label.style.marginTop = 0;
        label.style.marginBottom = 0;
        label.style.paddingTop = 0;
        label.style.paddingBottom = 0;
        return label;
    }

    private void SetBorder(VisualElement el, Color color, float width)
    {
        el.style.borderTopColor = color;
        el.style.borderBottomColor = color;
        el.style.borderLeftColor = color;
        el.style.borderRightColor = color;
        el.style.borderTopWidth = width;
        el.style.borderBottomWidth = width;
        el.style.borderLeftWidth = width;
        el.style.borderRightWidth = width;
    }

    // --- PUBLIC UPDATE & KNOCKDOWN API ---

    public void UpdatePlayerHealth(int current, int max)
    {
        float pct = Mathf.Clamp01((float)current / Mathf.Max(1, max));
        playerHealthFill.style.width = Length.Percent(pct * 100f);
        playerHealthFill.style.backgroundColor = pct <= 0.25f ? VBMedRed : VBBrightRed;
    }

    public void UpdateOpponentHealth(int current, int max)
    {
        float pct = Mathf.Clamp01((float)current / Mathf.Max(1, max));
        opponentHealthFill.style.width = Length.Percent(pct * 100f);
        opponentHealthFill.style.backgroundColor = pct <= 0.25f ? VBMedRed : VBBrightRed;
    }

    public void StartKnockdownCount(bool isOpponentDown, int targetGetUpCount = 7)
    {
        if (knockdownInProgress) return;
        StartCoroutine(KnockdownCountRoutine(isOpponentDown, targetGetUpCount));
    }

    private IEnumerator KnockdownCountRoutine(bool isOpponentDown, int targetGetUpCount)
    {
        knockdownInProgress = true;
        knockdownOverlay.style.display = DisplayStyle.Flex;
        knockdownTitleLabel.text = isOpponentDown ? $"{opponentName} DOWN!" : $"{playerName} DOWN!";

        for (int count = 1; count <= 10; count++)
        {
            knockdownCountLabel.text = count.ToString();
            knockdownCountLabel.style.color = (count % 2 == 1) ? VBBrightRed : VBMedRed;
            VirtualBoyAudio.Instance?.PlayTelegraphChirp();

            yield return new WaitForSeconds(0.85f);

            // Fighter gets back up before 10 (if targetGetUpCount <= 10)
            if (count == targetGetUpCount && targetGetUpCount <= 10)
            {
                knockdownTitleLabel.text = "FIGHT!";
                knockdownCountLabel.text = "UP!";
                knockdownCountLabel.style.color = VBBrightRed;
                yield return new WaitForSeconds(0.6f);

                knockdownOverlay.style.display = DisplayStyle.None;
                knockdownInProgress = false;
                yield break;
            }
        }

        // Reached 10: Knockout!
        matchActive = false;
        knockdownTitleLabel.text = isOpponentDown ? "K.O. — YOU WIN!" : "K.O. — DEFEAT";
        knockdownCountLabel.text = "10";
        knockdownCountLabel.style.color = VBBrightRed;
        VirtualBoyAudio.Instance?.PlayCounterHit();
    }

    private void AdvanceRound()
    {
        if (currentRound >= maxRounds)
        {
            matchActive = false;
            knockdownOverlay.style.display = DisplayStyle.Flex;
            knockdownTitleLabel.text = "TIME UP";
            knockdownCountLabel.text = "DECISION";
            return;
        }

        currentRound++;
        roundLabel.text = $"RND {currentRound}";
        timeRemaining = roundDuration;
    }
}
Use code with caution.

2. Connecting the HUD to Your Combat Scripts

• Opponent Damage & Knockdown: Inside OpponentBrain.TakeDamage, call TeleroboxerHUD.Instance?.UpdateOpponentHealth(currentHealth, maxHealth); right after clamping currentHealth. When currentHealth == 0, trigger TeleroboxerHUD.Instance?.StartKnockdownCount(isOpponentDown: true, targetGetUpCount: 11); (setting targetGetUpCount above 10 forces a full 10-count K.O., or pass 7 on the first knockdown to let the opponent rise at 75% health).
• Player Health & Knockdown: Track playerHealth (default 100) in PlayerFistController, subtract damage inside OpponentBrain.EvaluatePlayerHit, and call TeleroboxerHUD.Instance?.UpdatePlayerHealth(playerHealth, 100);.
• URP Post-Processing Compatibility: Because UI Toolkit renders in screen space after the camera blit pass unless configured otherwise, setting your PanelSettings Render Mode to World Space or Screen Space - Camera ensures the VirtualBoyQuantize scanlines pass right over the HUD text and health bars for a unified CRT/LED display look.
Would you like to add:
Wireframe arena ring ropes & crowd backdrop that scroll with the player's dodge swayHit-stop freeze frames & 1-pixel #FF0000 spark bursts on punch impactsA complete, downloadable .zip Unity 7 starter project bundling all scripts, the URP shader, and setup instructions?

Hit-stop freeze frames & 1-pixel #FF0000 spark bursts on punch impacts

To give every punch, guard clang, and counter-hit the visceral crunch of the 1995 Virtual Boy arcade original, add a centralized ImpactJuiceManager that freezes Time.timeScale for a few real-time milliseconds (hit-stop) while spawning a procedural burst of crisp, unlit #FF0000 square pixel particles at the exact collision point.

1. Hit-Stop & Pixel Spark Manager (ImpactJuiceManager.cs)

Attach this script to an empty JuiceManager GameObject in your scene. It procedurally generates a 1×1 white pixel sprite, configures a URP-compatible ParticleSystem using UnscaledTime (so sparks continue flying outward during the freeze frame), and provides three impact presets: Guard Block, Standard Hit, and Counter-Hit.
csharp
using System.Collections;
using UnityEngine;

public class ImpactJuiceManager : MonoBehaviour
{
    public static ImpactJuiceManager Instance { get; private set; }

    [Header("Hit-Stop Durations (Seconds)")]
    public float blockHitStop = 0.035f;
    public float normalHitStop = 0.055f;
    public float counterHitStop = 0.095f;

    [Header("Optional Display Flash Reference")]
    public VirtualBoyDisplayController displayController;

    private ParticleSystem sparkSystem;
    private Coroutine hitStopRoutine;

    // Exact Virtual Boy Bright Red (#FF0000) & Medium Red (#AA0000)
    private static readonly Color VBBrightRed = new Color(1f, 0f, 0f, 1f);
    private static readonly Color VBMedRed = new Color(0.667f, 0f, 0f, 1f);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        BuildPixelSparkSystem();
    }

    private void BuildPixelSparkSystem()
    {
        GameObject psObj = new GameObject("VB_PixelSparks");
        psObj.transform.SetParent(transform, false);

        sparkSystem = psObj.AddComponent<ParticleSystem>();
        var main = sparkSystem.main;
        main.playOnAwake = false;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        // Critical: Run sparks in Unscaled Time so they burst outward during Hit-Stop
        main.useUnscaledTime = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.14f, 0.26f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 8.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.065f); // Crisp pixel squares
        main.gravityModifier = 0.8f;
        main.maxParticles = 200;

        // Radial burst emission
        var emission = sparkSystem.emission;
        emission.enabled = false;

        var shape = sparkSystem.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.05f;

        // Snap color from Bright Red (#FF0000) to Medium Red (#AA0000) before vanishing
        var colorOverLifetime = sparkSystem.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(VBBrightRed, 0f), new GradientColorKey(VBMedRed, 0.75f), new GradientColorKey(Color.black, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.85f), new GradientAlphaKey(0f, 1f) }
        );
        colorOverLifetime.color = grad;

        // Build unlit 1x1 pixel material for URP
        var renderer = sparkSystem.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;

        Texture2D pixelTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        pixelTex.filterMode = FilterMode.Point;
        pixelTex.SetPixel(0, 0, Color.white);
        pixelTex.Apply();

        Shader unlitShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (unlitShader == null) unlitShader = Shader.Find("Particles/Standard Unlit");

        Material mat = new Material(unlitShader);
        mat.SetTexture("_BaseMap", pixelTex);
        mat.SetTexture("_MainTex", pixelTex);
        mat.color = VBBrightRed;
        renderer.material = mat;
    }

    // --- PUBLIC TRIGGER METHODS ---

    public void TriggerGuardSpark(Vector3 worldPoint)
    {
        SpawnSparks(worldPoint, count: 10, speedMultiplier: 0.75f, startColor: VBMedRed);
        StartHitStop(blockHitStop);
    }

    public void TriggerPunchImpact(Vector3 worldPoint, bool isCounterHit = false)
    {
        if (isCounterHit)
        {
            SpawnSparks(worldPoint, count: 28, speedMultiplier: 1.35f, startColor: VBBrightRed);
            StartHitStop(counterHitStop);
            displayController?.TriggerImpactFlash(0.09f);
        }
        else
        {
            SpawnSparks(worldPoint, count: 16, speedMultiplier: 1.0f, startColor: VBBrightRed);
            StartHitStop(normalHitStop);
        }
    }

    private void SpawnSparks(Vector3 position, int count, float speedMultiplier, Color startColor)
    {
        if (sparkSystem == null) return;

        sparkSystem.transform.position = position;
        var main = sparkSystem.main;
        main.startColor = startColor;
        main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f * speedMultiplier, 8.5f * speedMultiplier);

        sparkSystem.Emit(count);
    }

    private void StartHitStop(float duration)
    {
        if (hitStopRoutine != null) StopCoroutine(hitStopRoutine);
        hitStopRoutine = StartCoroutine(HitStopRoutine(duration));
    }

    private IEnumerator HitStopRoutine(float duration)
    {
        Time.timeScale = 0f;
        yield return new WaitForSecondsRealtime(duration);
        Time.timeScale = 1f;
        hitStopRoutine = null;
    }

    private void OnDestroy()
    {
        // Safety reset if destroyed mid-freeze
        Time.timeScale = 1f;
    }
}
Use code with caution.

2. Wiring Exact Contact Points in PlayerFistController.cs & OpponentPart.cs

Update CheckHitOpponent in PlayerFistController.cs so it passes the exact hit.point from the raycast into OpponentPart.ReceiveImpact(int damage, Vector3 hitPoint).

In PlayerFistController.cs:

csharp
private void CheckHitOpponent(float verticalAimOffset)
{
    Vector3 aimDir = (transform.forward + Vector3.up * verticalAimOffset).normalized;
    if (Physics.Raycast(transform.position, aimDir, out RaycastHit hit, 3.0f))
    {
        if (hit.collider.TryGetComponent<OpponentPart>(out var part))
        {
            part.ReceiveImpact(10, hit.point);
        }
    }
}
Use code with caution.

In OpponentPart.cs:

csharp
public void ReceiveImpact(int damage, Vector3 hitPoint)
{
    if (partType == PartType.GuardShield)
    {
        VirtualBoyAudio.Instance?.PlayGuardClang();
        ImpactJuiceManager.Instance?.TriggerGuardSpark(hitPoint);
        StartCoroutine(RecoilRoutine(new Vector3(0f, 0f, 0.08f), new Color(0.667f, 0f, 0f)));
        return;
    }

    bool isCounter = (brain.CurrentState == OpponentBrain.AIState.Telegraphing);

    if (isCounter)
        VirtualBoyAudio.Instance?.PlayCounterHit();
    else
        VirtualBoyAudio.Instance?.PlayPunchImpact();

    ImpactJuiceManager.Instance?.TriggerPunchImpact(hitPoint, isCounter);

    brain.TakeDamage(damage, partType);
    StartCoroutine(RecoilRoutine(new Vector3(Random.Range(-0.1f, 0.1f), 0.12f, 0.25f), Color.red));
}
Use code with caution.

3. Player Impact Feedback (When Opponent Hits You)

Inside OpponentBrain.EvaluatePlayerHit, spawn sparks slightly in front of the player's camera (player.transform.position + player.transform.forward * 0.65f):
• When Blocked: Call ImpactJuiceManager.Instance?.TriggerGuardSpark(player.transform.position + player.transform.forward * 0.65f);
• When Unblocked: Call ImpactJuiceManager.Instance?.TriggerPunchImpact(player.transform.position + player.transform.forward * 0.65f, isCounterHit: false);
Would you like to add:
Wireframe arena ring ropes & crowd backdrop that scroll with the player's dodge swayA complete, downloadable .zip Unity 7 starter project bundling all scripts, the URP quantization shader, and setup instructions?

Wireframe arena ring ropes & crowd backdrop that scroll with the player's dodge sway

To ground your Teleroboxer arena in 1995 Virtual Boy stereoscopic space, add a procedural WireframeArenaBackdrop script that builds four depth-separated parallax layers behind the opponent (Z = 2.5 to Z = 14.0):
1. Foreground & Rear Ring Ropes (Z = 2.5 to Z = 5.5): Three taut horizontal wireframe cables (#FF0000 top rope, #AA0000 middle/bottom ropes) anchored to corner turnbuckle posts (#550000).
2. Perspective Canvas Grid (Y = -1.6): Crisp 1-pixel #550000 perspective floor lines converging toward the back of the ring so the opponent appears anchored on a real boxing mat.
3. Distant Arena Crowd Tiers (Z = 9.0 & Z = 13.5): Stepped rows of minimalist Virtual Boy spectator silhouettes (#550000 and #AA0000) with subtle optical visors that bob rhythmically and shift with inverse parallax whenever the player dodges left, right, or ducks.

1. Procedural Wireframe Arena & Parallax Crowd (WireframeArenaBackdrop.cs)

Attach this script to an empty ArenaBackdrop GameObject at (0, 0, 0) and drag your Main Camera (with PlayerFistController) into the Player Camera slot. It uses LineRenderer components with URP-compatible unlit materials so every rope and grid line stays razor-sharp at any resolution.
csharp
using System.Collections.Generic;
using UnityEngine;

public class WireframeArenaBackdrop : MonoBehaviour
{
    [Header("Camera Reference for Dodge Parallax")]
    public Transform playerCamera;

    [Header("Parallax Multipliers")]
    public float ringRopeParallax = 0.25f;
    public float nearCrowdParallax = 0.55f;
    public float farCrowdParallax = 0.80f;

    [Header("Ring Dimensions")]
    public float ringHalfWidth = 3.8f;
    public float ringFrontZ = 2.2f;
    public float ringBackZ = 5.8f;
    public float floorY = -1.55f;

    // Exact Virtual Boy 4-Shade Palette
    private static readonly Color VBDarkRed = new Color(0.333f, 0f, 0f, 1f);    // #550000
    private static readonly Color VBMedRed = new Color(0.667f, 0f, 0f, 1f);     // #AA0000
    private static readonly Color VBBrightRed = new Color(1f, 0f, 0f, 1f);      // #FF0000

    private Transform ringLayer;
    private Transform nearCrowdLayer;
    private Transform farCrowdLayer;

    private Vector3 camStartPos;
    private Material lineMaterial;
    private readonly List<Transform> crowdSpectators = new List<Transform>();

    private void Awake()
    {
        Shader unlitShader = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlitShader == null) unlitShader = Shader.Find("Unlit/Color");
        lineMaterial = new Material(unlitShader);

        ringLayer = CreateLayer("Layer_RingRopesAndMat");
        nearCrowdLayer = CreateLayer("Layer_CrowdTierNear");
        farCrowdLayer = CreateLayer("Layer_CrowdTierFar");

        BuildRingFloorGrid();
        BuildRingPostsAndRopes();
        BuildCrowdTier(nearCrowdLayer, zDepth: 9.5f, baseY: -0.4f, count: 18, spacing: 0.72f, shade: VBMedRed, scale: 0.42f);
        BuildCrowdTier(farCrowdLayer, zDepth: 13.5f, baseY: 0.85f, count: 24, spacing: 0.78f, shade: VBDarkRed, scale: 0.34f);
    }

    private void Start()
    {
        if (playerCamera == null && Camera.main != null)
            playerCamera = Camera.main.transform;

        if (playerCamera != null)
            camStartPos = playerCamera.localPosition;
    }

    private void LateUpdate()
    {
        if (playerCamera != null)
        {
            Vector3 camDelta = playerCamera.localPosition - camStartPos;

            // Shift deeper layers proportionally to camera dodge/duck sway for strong 3D depth separation
            ringLayer.localPosition = new Vector3(camDelta.x * ringRopeParallax, camDelta.y * ringRopeParallax * 0.5f, 0f);
            nearCrowdLayer.localPosition = new Vector3(camDelta.x * nearCrowdParallax, camDelta.y * nearCrowdParallax * 0.6f, 0f);
            farCrowdLayer.localPosition = new Vector3(camDelta.x * farCrowdParallax, camDelta.y * farCrowdParallax * 0.7f, 0f);
        }

        // Subtle rhythmic crowd cheer bobbing
        float waveTime = Time.time * 4.5f;
        for (int i = 0; i < crowdSpectators.Count; i++)
        {
            Transform spec = crowdSpectators[i];
            Vector3 pos = spec.localPosition;
            pos.y += Mathf.Sin(waveTime + i * 0.65f) * 0.0012f;
            spec.localPosition = pos;
        }
    }

    private Transform CreateLayer(string layerName)
    {
        GameObject go = new GameObject(layerName);
        go.transform.SetParent(transform, false);
        return go.transform;
    }

    private void BuildRingFloorGrid()
    {
        // Longitudinal perspective lines from front to back of ring
        int gridColumns = 8;
        for (int i = 0; i <= gridColumns; i++)
        {
            float t = (float)i / gridColumns;
            float x = Mathf.Lerp(-ringHalfWidth, ringHalfWidth, t);
            CreateLine(ringLayer, $"MatLineZ_{i}", new Vector3[]
            {
                new Vector3(x, floorY, ringFrontZ - 1.5f),
                new Vector3(x, floorY, ringBackZ)
            }, VBDarkRed, 0.018f);
        }

        // Horizontal cross-lines across the mat
        int gridRows = 5;
        for (int r = 0; r <= gridRows; r++)
        {
            float t = (float)r / gridRows;
            float z = Mathf.Lerp(ringFrontZ - 1.0f, ringBackZ, t);
            CreateLine(ringLayer, $"MatLineX_{r}", new Vector3[]
            {
                new Vector3(-ringHalfWidth, floorY, z),
                new Vector3(ringHalfWidth, floorY, z)
            }, VBDarkRed, 0.018f);
        }
    }

    private void BuildRingPostsAndRopes()
    {
        float postTopY = floorY + 2.15f;

        // Left & Right Rear Corner Posts
        Vector3 leftBottom = new Vector3(-ringHalfWidth, floorY, ringBackZ);
        Vector3 leftTop = new Vector3(-ringHalfWidth, postTopY, ringBackZ);
        Vector3 rightBottom = new Vector3(ringHalfWidth, floorY, ringBackZ);
        Vector3 rightTop = new Vector3(ringHalfWidth, postTopY, ringBackZ);

        CreateLine(ringLayer, "Post_BackLeft", new[] { leftBottom, leftTop }, VBMedRed, 0.055f);
        CreateLine(ringLayer, "Post_BackRight", new[] { rightBottom, rightTop }, VBMedRed, 0.055f);

        // Front-to-Back Side Posts (framing the edges of the Virtual Boy viewport)
        Vector3 frontLeftBottom = new Vector3(-ringHalfWidth * 1.15f, floorY, ringFrontZ);
        Vector3 frontLeftTop = new Vector3(-ringHalfWidth * 1.15f, postTopY + 0.25f, ringFrontZ);
        Vector3 frontRightBottom = new Vector3(ringHalfWidth * 1.15f, floorY, ringFrontZ);
        Vector3 frontRightTop = new Vector3(ringHalfWidth * 1.15f, postTopY + 0.25f, ringFrontZ);

        CreateLine(ringLayer, "Post_FrontLeft", new[] { frontLeftBottom, frontLeftTop }, VBDarkRed, 0.045f);
        CreateLine(ringLayer, "Post_FrontRight", new[] { frontRightBottom, frontRightTop }, VBDarkRed, 0.045f);

        // 3 Horizontal Ring Ropes (Back Wall + Left/Right Side Ropes)
        float[] ropeHeights = { floorY + 0.65f, floorY + 1.30f, floorY + 1.95f };
        Color[] ropeColors = { VBDarkRed, VBMedRed, VBBrightRed };

        for (int i = 0; i < 3; i++)
        {
            float y = ropeHeights[i];
            float frontY = y + (i * 0.06f);
            Color col = ropeColors[i];

            // Rear rope behind opponent
            CreateLine(ringLayer, $"BackRope_{i}", new[]
            {
                new Vector3(-ringHalfWidth, y, ringBackZ),
                new Vector3(ringHalfWidth, y, ringBackZ)
            }, col, 0.026f);

            // Left & right side perspective ropes
            CreateLine(ringLayer, $"LeftRope_{i}", new[]
            {
                new Vector3(-ringHalfWidth * 1.15f, frontY, ringFrontZ),
                new Vector3(-ringHalfWidth, y, ringBackZ)
            }, col, 0.024f);

            CreateLine(ringLayer, $"RightRope_{i}", new[]
            {
                new Vector3(ringHalfWidth * 1.15f, frontY, ringFrontZ),
                new Vector3(ringHalfWidth, y, ringBackZ)
            }, col, 0.024f);
        }
    }

    private void BuildCrowdTier(Transform parent, float zDepth, float baseY, int count, float spacing, Color shade, float scale)
    {
        // Arena bleacher horizontal tier line
        float totalWidth = count * spacing;
        CreateLine(parent, "BleacherBar", new[]
        {
            new Vector3(-totalWidth * 0.55f, baseY - 0.15f, zDepth),
            new Vector3(totalWidth * 0.55f, baseY - 0.15f, zDepth)
        }, VBDarkRed, 0.03f);

        float startX = -((count - 1) * spacing) * 0.5f;
        for (int i = 0; i < count; i++)
        {
            float x = startX + i * spacing + Random.Range(-0.08f, 0.08f);
            float yOffset = (i % 2 == 0) ? 0f : 0.08f;

            GameObject spec = new GameObject($"Spectator_{i}");
            spec.transform.SetParent(parent, false);
            spec.transform.localPosition = new Vector3(x, baseY + yOffset, zDepth);

            // Wireframe head + shoulders silhouette
            Vector3[] silhouette = new Vector3[]
            {
                new Vector3(-0.35f * scale, -0.35f * scale, 0f),
                new Vector3(-0.35f * scale,  0.05f * scale, 0f),
                new Vector3(-0.15f * scale,  0.05f * scale, 0f),
                new Vector3(-0.15f * scale,  0.42f * scale, 0f),
                new Vector3( 0.15f * scale,  0.42f * scale, 0f),
                new Vector3( 0.15f * scale,  0.05f * scale, 0f),
                new Vector3( 0.35f * scale,  0.05f * scale, 0f),
                new Vector3( 0.35f * scale, -0.35f * scale, 0f)
            };

            CreateLine(spec.transform, "Outline", silhouette, shade, 0.02f);
            crowdSpectators.Add(spec.transform);
        }
    }

    private void CreateLine(Transform parent, string lineName, Vector3[] points, Color color, float width)
    {
        GameObject lineObj = new GameObject(lineName);
        lineObj.transform.SetParent(parent, false);

        var lr = lineObj.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.positionCount = points.Length;
        lr.SetPositions(points);
        lr.startWidth = width;
        lr.endWidth = width;
        lr.numCornerVertices = 2;

        Material instMat = new Material(lineMaterial);
        instMat.color = color;
        lr.material = instMat;
    }
}
Use code with caution.

2. How Depth & Dodge Sway Work Together

• 3D Parallax Illusion: Because PlayerFistController shifts Main Camera by ±0.65 units on X when dodging and -0.45 units on Y when ducking, LateUpdate() reads camDelta and shifts the deeper crowd tiers proportionally (0.25x for the ring ropes, 0.55x for the near crowd, and 0.80x for the far crowd). This keeps the opponent anchored at Z = 0 while making the background swing dramatically behind them—mirroring the Virtual Boy's stereoscopic depth separation on a flat display.
• 4-Shade Hierarchy: The top ring rope renders in Bright Red (#FF0000), the middle rope and front crowd tier in Medium Red (#AA0000), and the mat grid and upper bleachers in Dark Red (#550000), ensuring the opponent's silhouette never blends into the arena background.
Would you like me to package all of the scripts, shaders, and a one-click Unity Editor scene builder into a downloadable .zip starter project?

what is good name for this game?

I would go with REDLINE BOUT—it captures the high-contrast red-on-black Virtual Boy aesthetic, hints at pushing mechanical limits, and sounds like a classic 1995 arcade title.
Depending on the exact vibe you want for your Unity project, here are a few strong directions:

Retro 1995 Virtual Boy Arcade Style

• REDLINE BOUT —Punchy, aggressive, and ties directly to the red-on-black visual style and boxing rounds.
• V-PUNCH — A direct nod to the Virtual Boy hardware branding ("V-Tetris", "V-Bowling") with an unmistakable arcade hook.
• CRIMSON KNUCKLE — Classic mid-90s fighting game energy that highlights the first-person dual-fist combat.
• SCANLINE SLUGGER — Leans directly into the 224-line LED scanline shader and heavy punch impacts.

Mecha & Remote-Piloted Theme

• MECH-PUNCH — Clean, immediate, and tells the player exactly what the game is in two syllables.
• SERVO STRIKE — Emphasizes the modular, separately articulated robot limbs and mechanical wind-ups.
• REMOTE RUMBLE — Plays directly on the original Teleroboxer premise of piloting a giant robot fighter from a distance.
• IRON TELEGRAPH — Highlights the core gameplay loop of reading robotic limb tells and landing counter-hits.

Tech & Wireframe Minimalist

• VECTOR BOUT — Fits the wireframe ring ropes, perspective floor grid, and crisp 1-pixel spark bursts.
• MONOCHROME HEAVYWEIGHT — Bold, slightly modern indie-retro title that stands out on a storefront like Steam or itch.io.
If you'd like to narrow these down or brainstorm variations, let me know:
• Which angle you prefer (pure 90s retro tribute, mecha/sci-fi, or minimalist indie)
• Whether you want a one-word title or a two-word arcade title
I can also generate a 4-shade red-on-black title screen logo or package the full .zip Unity 7 starter project under the name you pick.

yes, generte zip Retro.ServoBout; make this one a Controler game to start

Something went wrong and an AI response wasn't generated.