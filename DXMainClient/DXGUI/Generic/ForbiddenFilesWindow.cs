using System;
using ClientCore;
using ClientCore.Extensions;
using ClientGUI;
using Microsoft.Xna.Framework;
using Rampastring.XNAUI;
using Rampastring.XNAUI.XNAControls;

namespace DTAClient.DXGUI.Generic
{
    /// <summary>
    /// A fixed-size window that informs the user about files that interfere
    /// with the mod, allowing them to either close the client or delete the files.
    /// </summary>
    public class ForbiddenFilesWindow : XNAWindow
    {
        public const int WINDOW_WIDTH = 520;
        public const int WINDOW_HEIGHT = 320;
        private const int MARGIN = 20;

        public ForbiddenFilesWindow(WindowManager windowManager) : base(windowManager) { }

        public event EventHandler CloseGameClicked;
        public event EventHandler DeleteFilesClicked;

        private XNALabel lblCaption;
        private XNALabel lblDescription;
        private XNAClientButton btnCloseGame;
        private XNAClientButton btnDeleteFiles;

        public override void Initialize()
        {
            Name = nameof(ForbiddenFilesWindow);
            ClientRectangle = new Rectangle(0, 0, WINDOW_WIDTH, WINDOW_HEIGHT);
            DrawBorders = true;
            BorderColor = AssetLoader.GetColorFromString(ClientConfiguration.Instance.WindowBorderColor);

            lblCaption = new XNALabel(WindowManager);
            lblCaption.Name = nameof(lblCaption);
            lblCaption.FontIndex = 1;
            lblCaption.ClientRectangle = new Rectangle(MARGIN, 16, 0, 0);
            lblCaption.Text = "Interfering Files Detected".L10N("Client:Main:InterferingFilesDetectedTitle");
            AddChild(lblCaption);

            lblDescription = new XNALabel(WindowManager);
            lblDescription.Name = nameof(lblDescription);
            lblDescription.ClientRectangle = new Rectangle(MARGIN, 48, 0, 0);
            AddChild(lblDescription);

            btnCloseGame = new XNAClientButton(WindowManager);
            btnCloseGame.Name = nameof(btnCloseGame);
            btnCloseGame.ClientRectangle = new Rectangle(MARGIN,
                WINDOW_HEIGHT - UIDesignConstants.BUTTON_HEIGHT - MARGIN,
                UIDesignConstants.BUTTON_WIDTH_133, UIDesignConstants.BUTTON_HEIGHT);
            btnCloseGame.Text = "Close Game".L10N("Client:Main:ButtonCloseGame");
            btnCloseGame.LeftClick += BtnCloseGame_LeftClick;
            AddChild(btnCloseGame);

            btnDeleteFiles = new XNAClientButton(WindowManager);
            btnDeleteFiles.Name = nameof(btnDeleteFiles);
            btnDeleteFiles.ClientRectangle = new Rectangle(
                WINDOW_WIDTH - UIDesignConstants.BUTTON_WIDTH_133 - MARGIN,
                WINDOW_HEIGHT - UIDesignConstants.BUTTON_HEIGHT - MARGIN,
                UIDesignConstants.BUTTON_WIDTH_133, UIDesignConstants.BUTTON_HEIGHT);
            btnDeleteFiles.Text = "Delete Files".L10N("Client:Main:ButtonDeleteInterferingFiles");
            btnDeleteFiles.LeftClick += BtnDeleteFiles_LeftClick;
            AddChild(btnDeleteFiles);

            base.Initialize();

            WindowManager.CenterControlOnScreen(this);
        }

        public void SetDescription(string description)
        {
            lblDescription.Text = Renderer.FixText(description, lblDescription.FontIndex, Width - (MARGIN * 2)).Text;
        }

        public void Close()
        {
            if (Parent is DarkeningPanel panel)
            {
                panel.Hide();
                panel.Hidden += Panel_Hidden;
            }
            else
            {
                Disable();
            }
        }

        private void Panel_Hidden(object sender, EventArgs e)
        {
            var panel = (DarkeningPanel)sender;
            WindowManager.RemoveControl(panel);
            panel.Hidden -= Panel_Hidden;
        }

        private void BtnCloseGame_LeftClick(object sender, EventArgs e) => CloseGameClicked?.Invoke(this, EventArgs.Empty);

        private void BtnDeleteFiles_LeftClick(object sender, EventArgs e) => DeleteFilesClicked?.Invoke(this, EventArgs.Empty);
    }
}
