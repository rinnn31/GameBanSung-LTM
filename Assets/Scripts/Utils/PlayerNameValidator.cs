using TMPro;
using UnityEngine;

namespace GunGunAZ.Utils {
    [CreateAssetMenu(fileName = "PlayerNameValidator", menuName = "TextMeshPro/Input Validators/Player Name Validator")]
    public class PlayerNameValidator : TMP_InputValidator {
        public override char Validate(ref string text, ref int pos, char ch) {
            if (text.Length + 1 > 16) return (char)0;

            if (IsValidCharacter(ch)) {
                text = text.Insert(pos, ch.ToString());
                pos++;
                return ch;
            }

            return (char)0;
        }

        private bool IsValidCharacter(char ch) {
            if (ch >= 'a' && ch <= 'z') return true;
            if (ch >= 'A' && ch <= 'Z') return true;
            if (ch >= '0' && ch <= '9') return true;
            if (ch == '@' || ch == '#' || ch == '_') return true;

            return false;
        }
    }

}
