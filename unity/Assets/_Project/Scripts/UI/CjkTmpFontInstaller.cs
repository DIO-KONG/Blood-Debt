using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BloodDebt.UI
{
    /// <summary>
    /// Installs an in-memory cloned TMP_FontAsset with an OS dynamic CJK fallback
    /// so Chinese & English render crisply without modifying disk LiberationSans SDF assets.
    /// </summary>
    public static class CjkTmpFontInstaller
    {
        private static readonly string[] OsFontCandidates =
        {
            "PingFang SC",
            "Hiragino Sans GB",
            "Heiti SC",
            "STHeiti",
            "Arial Unicode MS",
            "Microsoft YaHei"
        };

        public static void Install(Component root, out TMP_FontAsset clonedFont, out TMP_FontAsset cjkFallback)
        {
            clonedFont = null;
            cjkFallback = null;
            if (!Application.isPlaying || root == null)
            {
                return;
            }

            TMP_Text[] texts = root.GetComponentsInChildren<TMP_Text>(true);
            bool allSupportCjk = texts.Length > 0;
            for (int i = 0; i < texts.Length; i++)
            {
                TMP_FontAsset f = texts[i].font;
                if (f == null || !f.HasCharacter('血') || !f.HasCharacter('伊'))
                {
                    allSupportCjk = false;
                    break;
                }
            }
            if (allSupportCjk)
            {
                return;
            }

            Font osFont = Font.CreateDynamicFontFromOSFont(OsFontCandidates, 32);
            if (osFont == null)
            {
                return;
            }

            cjkFallback = TMP_FontAsset.CreateFontAsset(osFont);
            if (cjkFallback == null)
            {
                return;
            }

            TMP_FontAsset baseFont = texts.Length > 0 && texts[0].font != null ? texts[0].font : TMP_Settings.defaultFontAsset;
            if (baseFont == null)
            {
                for (int i = 0; i < texts.Length; i++)
                {
                    texts[i].font = cjkFallback;
                }
                return;
            }

            clonedFont = Object.Instantiate(baseFont);
            clonedFont.fallbackFontAssetTable = new List<TMP_FontAsset>(baseFont.fallbackFontAssetTable ?? new List<TMP_FontAsset>())
            {
                cjkFallback
            };

            for (int i = 0; i < texts.Length; i++)
            {
                texts[i].font = clonedFont;
            }
        }

        public static void Cleanup(ref TMP_FontAsset clonedFont, ref TMP_FontAsset cjkFallback)
        {
            if (cjkFallback != null)
            {
                Object.Destroy(cjkFallback);
                cjkFallback = null;
            }
            if (clonedFont != null)
            {
                Object.Destroy(clonedFont);
                clonedFont = null;
            }
        }
    }
}
