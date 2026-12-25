namespace ScrapFighter
{
    /// <summary>Where a part rides. 0 = the screen-left side of the robot, 1 = screen-right.</summary>
    public enum Anchor
    {
        Pelvis, Waist, Torso, Neck, Head, Shoulder0, Shoulder1, Bicep0, Bicep1, Tricep0, Tricep1, Fore0, Fore1, Fist0, Fist1,
        Thigh0, Thigh1, Knee0, Knee1, Shin0, Shin1, Ankle0, Ankle1, Foot0, Foot1
    }

    /// <summary>The three punches each hand throws. A straight from the lead (left) hand is the jab, from the rear the cross.</summary>
    public enum PunchType { Straight, Hook, Upper }

    /// <summary>A punch as the one it's coming at has to deal with it.</summary>
    public enum AttackKind { Jab, Hook, Upper, Body }

    public enum PunchResult { Ignored, Missed, Short, Blocked, Armor, Hit, Counter, Opening }
    public enum DefenseResult { Hit, Blocked, Evaded }

    /// <summary>How much the game says about a gap (RSB-T68): the key, the marks alone, or only how the robot stands.</summary>
    public enum PromptLevel { Keys, Marks, Pose }
}
