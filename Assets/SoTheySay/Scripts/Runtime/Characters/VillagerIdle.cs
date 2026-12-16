using SoTheySay.Player;
using UnityEngine;

namespace SoTheySay.Characters
{
    /// <summary>
    /// Look-test behaviour for a villager: stands in place, turns to keep an eye on Pip
    /// when he comes close, and changes expression (calm, suspicious, startled).
    /// </summary>
    public class VillagerIdle : MonoBehaviour
    {
        public Transform pip;
        public FaceSwitcher face;
        public string calmFace = "smug";
        public string watchingFace = "suspicious";
        public string startledFace = "shocked";
        public float noticeRadius = 5.5f;
        public float startleRadius = 1.1f;
        public float turnSpeed = 120f;

        Quaternion restRotation;
        string shown;

        void Start() => restRotation = transform.rotation;

        void Update()
        {
            if (pip == null) return;
            Vector3 to = pip.position - transform.position;
            to.y = 0;
            float d = to.magnitude;
            Quaternion want = d < noticeRadius && d > 0.01f ? Quaternion.LookRotation(to) : restRotation;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, want, turnSpeed * Time.deltaTime);

            var pc = pip.GetComponent<PipController>();
            bool sneaking = pc != null && pc.Sneaking;
            string expr = d < startleRadius ? startledFace : d < noticeRadius && !sneaking ? watchingFace : calmFace;
            if (expr != shown && face != null)
            {
                face.Set(expr);
                shown = expr;
            }
        }
    }
}
