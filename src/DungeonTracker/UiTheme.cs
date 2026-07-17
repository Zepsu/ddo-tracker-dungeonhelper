using System.Drawing;

namespace DungeonTracker;

/// <summary>Shared dark-theme control styling for the hosted Dungeon Helper plugin UI.</summary>
internal static class UiTheme
{
    public static readonly Color PanelBack = Color.FromArgb(28, 32, 40);
    public static readonly Color TextPrimary = Color.WhiteSmoke;
    public static readonly Color TextMuted = Color.FromArgb(170, 180, 195);
    public static readonly Color Accent = Color.FromArgb(230, 210, 120);
    public static readonly Color ButtonBack = Color.FromArgb(48, 56, 70);
    public static readonly Color ButtonBackHover = Color.FromArgb(64, 76, 96);
    public static readonly Color ButtonBackDown = Color.FromArgb(38, 44, 56);
    public static readonly Color ButtonBorder = Color.FromArgb(160, 145, 80);
    public static readonly Color ButtonDisabledBack = Color.FromArgb(36, 40, 48);
    public static readonly Color ButtonDisabledText = Color.FromArgb(110, 118, 130);

    public static void StyleButton(Button button)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.UseVisualStyleBackColor = false;
        button.BackColor = ButtonBack;
        button.ForeColor = TextPrimary;
        button.FlatAppearance.BorderColor = ButtonBorder;
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.MouseOverBackColor = ButtonBackHover;
        button.FlatAppearance.MouseDownBackColor = ButtonBackDown;
        button.Cursor = Cursors.Hand;

        void ApplyEnabledColors()
        {
            if (button.Enabled)
            {
                button.BackColor = ButtonBack;
                button.ForeColor = TextPrimary;
                button.FlatAppearance.BorderColor = ButtonBorder;
            }
            else
            {
                button.BackColor = ButtonDisabledBack;
                button.ForeColor = ButtonDisabledText;
                button.FlatAppearance.BorderColor = Color.FromArgb(70, 78, 90);
            }
        }

        button.EnabledChanged += (_, _) => ApplyEnabledColors();
        ApplyEnabledColors();
    }

    public static void StyleOption(Control control)
    {
        control.ForeColor = TextPrimary;
        control.BackColor = PanelBack;
        if (control is CheckBox chk)
        {
            chk.FlatStyle = FlatStyle.Flat;
            chk.UseVisualStyleBackColor = false;
        }
        else if (control is RadioButton rb)
        {
            rb.FlatStyle = FlatStyle.Flat;
            rb.UseVisualStyleBackColor = false;
        }
    }
}
