using UnityEngine;
using UnityEngine.InputSystem;

namespace SoTheySay.Characters
{
    /// <summary>
    /// Swaps a character's drawn face between expressions and blinks now and then.
    /// Each expression has an open-eyed and a blinking texture.
    /// </summary>
    public class FaceSwitcher : MonoBehaviour
    {
        public Renderer faceRenderer;
        public string[] expressionNames;
        public Texture2D[] faces;
        public Texture2D[] blinks;
        public int current;

        [Tooltip("Number keys 1-9 pick an expression (for trying faces out).")]
        public bool numberKeysPickExpression;

        public float blinkMin = 2f, blinkMax = 5f, blinkLength = 0.12f;

        MaterialPropertyBlock block;
        float nextBlink, blinkUntil;
        bool blinking;

        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

        void OnEnable()
        {
            Apply(false);
            nextBlink = Time.time + Random.Range(blinkMin, blinkMax);
        }

        public void Set(int index)
        {
            if (faces == null || faces.Length == 0) return;
            current = Mathf.Clamp(index, 0, faces.Length - 1);
            Apply(blinking);
        }

        public void Set(string expression)
        {
            if (expressionNames == null) return;
            int i = System.Array.IndexOf(expressionNames, expression);
            if (i >= 0) Set(i);
        }

        void Update()
        {
            if (numberKeysPickExpression && Keyboard.current != null)
            {
                for (int i = 0; i < faces.Length && i < 9; i++)
                    if (Keyboard.current[Key.Digit1 + i].wasPressedThisFrame) Set(i);
            }
            if (!blinking && Time.time >= nextBlink)
            {
                blinking = true;
                blinkUntil = Time.time + blinkLength;
                Apply(true);
            }
            else if (blinking && Time.time >= blinkUntil)
            {
                blinking = false;
                nextBlink = Time.time + Random.Range(blinkMin, blinkMax);
                Apply(false);
            }
        }

        void Apply(bool blink)
        {
            if (faceRenderer == null || faces == null || faces.Length == 0) return;
            block ??= new MaterialPropertyBlock();
            faceRenderer.GetPropertyBlock(block);
            Texture2D tex = blink && blinks != null && current < blinks.Length && blinks[current] != null
                ? blinks[current]
                : faces[current];
            block.SetTexture(BaseMap, tex);
            faceRenderer.SetPropertyBlock(block);
        }
    }
}
