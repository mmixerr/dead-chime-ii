using UnityEngine;

public sealed partial class Chime
{
    // Title capture only. Sample t = frame / (frameCount - 1) at any rate.
    // The points refer to the authored Title poses, not the live combat rigs.
    public void FrameVista(int id, float t)
    {
        if (id != 1 && id != 2) return;
        t = Mathf.Clamp01(t);
        // Keep some velocity at the cuts so shorter excerpts also intercut.
        float u = t * (.66f + t * (1.02f - .68f * t));
        float v = 1f - u;
        Vector3 Path(Vector3 a, Vector3 b, Vector3 c, Vector3 d) =>
            a * (v*v*v) + b * (3f*v*v*u) + c * (3f*v*u*u) + d * (u*u*u);

        Vector3 position, target;
        float lens;
        int chapter = Chapter.Level;
        if (id == 1)
        {
            // Foreground, waterline, then the face or weak point.
            if (chapter == 1)
            {
                // Skim the left brazier, then turn in under the outstretched wings.
                position = Path(new Vector3(-5.09f,.23f,-12.1f), new Vector3(-5.16f,.48f,-7.72f),
                                new Vector3(-3.31f,1.81f,-5.27f), new Vector3(.04f,2.13f,-4.76f));
                target = Path(new Vector3(-.79f,.69f,-.58f), new Vector3(.37f,1.14f,.26f),
                              new Vector3(1.38f,2.44f,1.21f), new Vector3(1.68f,2.45f,1.56f));
                lens = Mathf.Lerp(57f,46f,u);
            }
            else if (chapter == 2)
            {
                // Slide across the blue reflection, then lift toward the crown.
                position = Path(new Vector3(4.34f,.33f,-13.09f), new Vector3(5.73f,.16f,-8.22f),
                                new Vector3(3.21f,.85f,-4.53f), new Vector3(1.15f,1.78f,-3.22f));
                target = Path(new Vector3(1.57f,.88f,.17f), new Vector3(2.07f,1.09f,1.62f),
                              new Vector3(1.66f,2.72f,2.1f), new Vector3(1.82f,2.50f,2.31f));
                lens = Mathf.Lerp(54f,41f,u);
            }
            else
            {
                // Pass the knight on his left and approach the jaws below the carapace.
                position = Path(new Vector3(-2.31f,.19f,-12.01f), new Vector3(-4.42f,.32f,-8.51f),
                                new Vector3(-4.64f,.66f,-5.07f), new Vector3(-1.07f,1.24f,-3.31f));
                target = Path(new Vector3(-.86f,.58f,-1.43f), new Vector3(-.54f,1.17f,-.56f),
                              new Vector3(1.31f,1.41f,.59f), new Vector3(1.57f,1.53f,1.03f));
                lens = Mathf.Lerp(62f,48f,u);
            }
        }
        else
        {
            if (chapter == 1)
            {
                // Pull up between the swinging chandeliers to reveal the full nave.
                position = Path(new Vector3(1.18f,4.11f,-14.53f), new Vector3(.88f,5.27f,-16.2f),
                                new Vector3(-.87f,7.44f,-17.87f), new Vector3(-1.88f,8.79f,-18.48f));
                target = Path(new Vector3(.63f,1.48f,1.74f), new Vector3(.17f,1.55f,2.01f),
                              new Vector3(-.23f,3.54f,2.72f), new Vector3(.05f,4.49f,3.74f));
                lens = Mathf.Lerp(54f,68f,u);
            }
            else if (chapter == 2)
            {
                // Transverse track across the ice arcades with the throne on axis.
                position = Path(new Vector3(-5.08f,5.86f,-14.63f), new Vector3(-3.28f,7.19f,-16.52f),
                                new Vector3(1.74f,6.74f,-16.44f), new Vector3(4.57f,5.42f,-14.58f));
                target = Path(new Vector3(1.61f,2.08f,3.41f), new Vector3(.79f,1.83f,4.38f),
                              new Vector3(.23f,1.71f,4.97f), new Vector3(-.57f,1.97f,4.89f));
                lens = Mathf.Lerp(64f,63f,u);
            }
            else
            {
                // Descend from the brood vault, letting the ribs rise through the frame.
                position = Path(new Vector3(1.63f,8.65f,-17.74f), new Vector3(.41f,7.69f,-16.85f),
                                new Vector3(-3.61f,5.53f,-15.08f), new Vector3(-4.37f,4.08f,-13.67f));
                target = Path(new Vector3(.04f,1.22f,-2.36f), new Vector3(.61f,1.74f,-1.38f),
                              new Vector3(.95f,2.68f,1.54f), new Vector3(.36f,3.17f,3.79f));
                lens = Mathf.Lerp(58f,66f,u);
            }
        }
        eye.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position, Vector3.up));
        eye.fieldOfView = lens;
    }
}
