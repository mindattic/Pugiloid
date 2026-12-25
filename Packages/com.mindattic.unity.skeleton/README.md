# MindAttic Skeleton

Wire bones and joints into a skeleton and use it in any Unity game. It comes with a human body: real proportions, real weights and joints that stop where a
person's do. There is no prefab, avatar or imported character to set up; a skeleton is a few lines of code.

## Put it in a game

Add it to the game's `Packages/manifest.json`. From a repo beside this one:

```json
"com.mindattic.unity.skeleton": "file:../../ScrapJockey.Game/Packages/com.mindattic.unity.skeleton"
```

or from GitHub: `"https://github.com/mindattic/ScrapJockey.Game.git?path=/Packages/com.mindattic.unity.skeleton"`.

## A person

```csharp
using MindAttic.Skeletons;

var pose = new SkeletonPose(Human.Build(height: 1.83f, mass: 80f));
pose.Set(Human.Chest, Quaternion.Euler(0f, 20f, 0f));   // turned as far as the joint goes, never further
pose.Solve();

Limb arm = Limb.Arm(pose, left: true);
arm.Reach(target, pole: Vector3.down, tip: handRotation);   // the elbow follows; the bones keep their length
```

`pose.At[i]` and `pose.Rot[i]` say where every joint is and how every bone lies. `pose.CentreOfMass` is the point the body balances on.

## Something of your own

```csharp
var crane = new SkeletonDef("Crane");
crane.Add("Base", null, Vector3.zero, new Vector3(0f, 2f, 0f), BoneLimits.Free, 500f);
crane.Add("Boom", "Base", new Vector3(0f, 2f, 0f), new Vector3(0f, 0f, 6f), new BoneLimits(-70f, 5f, 0f, 0f, 0f, 0f), 200f);
```

A bone joins its parent at `joint` and runs to `end`. In the rest pose nothing is turned, so limits are plain angles from there: X and Z swing the bone, Y twists it.
Give the right-hand side's limits and use `.Mirrored` for the left.

## Weight

```csharp
PhysicalBody body = PhysicalBody.Build(pose);   // a rigidbody and a capsule for each bone, with the skeleton's limits
body.Hold(pose);                                // its muscles pull toward this pose, no harder than each one can
body.Effort = 0f;                               // let go: it falls
body.Read(pose);                                // and here is where it landed
```

## Something to look at

`SkeletonRig` ties objects to bones: `rig.Bind(Human.HandL, glove)`, or `rig.Bind(animator)` for a character imported as Humanoid. Pose the skeleton the way the model stands before
binding, then call `rig.Apply()` each frame.

## Where the numbers come from

- **Weights and centres of mass:** de Leva (1996), for men, read from the tables in the [BMC notebooks](https://github.com/demotu/BMC/blob/master/notebooks/BodySegmentParameters.ipynb).
- **Lengths:** the usual shares of height after Drillis and Contini. Thigh and foot are checked against [Kavalieros et al. 2022, table 4](https://www.mdpi.com/2227-9032/10/10/2054); the others are still to be checked against a printed table.
- **Joint limits:** ordinary clinical ranges. Sources differ by ten or twenty degrees.
- **Strengths:** round figures for a fit adult, to be tuned.

## What it doesn't do

It doesn't balance or walk by itself, and it has no fingers. A body that is switched off and on again has to be built anew, because Unity's joints would count from wherever it lay.
