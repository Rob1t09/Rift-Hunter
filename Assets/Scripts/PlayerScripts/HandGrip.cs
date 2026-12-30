using System.Collections.Generic;
using UnityEngine;

//sevre prsty jedne ruky do pesti
public class HandGrip
{
    private readonly List<Transform> bones = new List<Transform>();
    private readonly List<Quaternion> closedRotations = new List<Quaternion>();

    //vola se v Awake, dokud ma ruka natazene prsty
    public HandGrip(Transform hand, bool isRight)
    {
        string side = "_l";
        if (isRight) side = "_r";

        Transform index = FindBone(hand, "index_01" + side);
        Transform middle = FindBone(hand, "middle_01" + side);
        Transform pinky = FindBone(hand, "pinky_01" + side);
        if (index == null || middle == null || pinky == null) return;

        Vector3 grip = (index.position - pinky.position).normalized;
        Vector3 fingers = (middle.position - hand.position).normalized;
        Vector3 palm = Vector3.Cross(grip, fingers);
        if (isRight) palm = -palm;
        Vector3 axis = Vector3.Cross(fingers, palm);

        string[] fingerNames = { "index", "middle", "ring", "pinky" };
        foreach (string finger in fingerNames)
        {
            CloseFinger(hand, finger, side, axis, 50f, 80f, 55f);
        }
        CloseFinger(hand, "thumb", side, axis, 25f, 35f, 35f);
    }

    //vola se v LateUpdate, az po animaci
    public void Close()
    {
        for (int i = 0; i < bones.Count; i++)
        {
            bones[i].localRotation = closedRotations[i];
        }
    }

    private void CloseFinger(Transform hand, string finger, string side, Vector3 axis, float first, float second, float third)
    {
        Transform[] joints =
        {
            FindBone(hand, finger + "_01" + side),
            FindBone(hand, finger + "_02" + side),
            FindBone(hand, finger + "_03" + side)
        };
        float[] angles = { first, second, third };

        for (int i = 0; i < joints.Length; i++)
        {
            if (joints[i] == null) continue;

            Quaternion open = joints[i].localRotation;
            joints[i].Rotate(axis, angles[i], Space.World);
            bones.Add(joints[i]);
            closedRotations.Add(joints[i].localRotation);
            joints[i].localRotation = open;
        }
    }

    private Transform FindBone(Transform hand, string boneName)
    {
        foreach (Transform bone in hand.GetComponentsInChildren<Transform>(true))
        {
            if (bone.name == boneName) return bone;
        }
        return null;
    }
}
