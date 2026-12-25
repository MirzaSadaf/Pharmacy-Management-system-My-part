using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WFAPharmacyManagement
{
    public partial class Main1 : Form
    {
        

        public Main1()
        {
            InitializeComponent();
            txtLoggedPerson.Enabled = true;
            txtLoggedPerson.ReadOnly = true;
            txtLoggedPerson.TabStop = false;
            txtLoggedPerson.BackColor = Views.Header;
            txtLoggedPerson.ForeColor = Views.Page;
            foreach (Control page in new Control[] { cart2, history13 })
            {
                page.Bounds = new Rectangle(panel1.Right + 8, panel2.Bottom + 8,
                    ClientSize.Width - panel1.Width - 16, ClientSize.Height - panel2.Height - 16);
                page.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top | AnchorStyles.Bottom;
            }
            panelSide.Height = btnCart.Height;
            panelSide.Top = btnCart.Top;
            Views.Try(cart2.Reload);
            cart2.Visible = true;
            history13.Visible = false;
            cart2.BringToFront();
        }

        public Main1(DataRow user) : this()
        {
            Text = btnStaff.Text = "Customer";
            txtLoggedPerson.Text = "Welcome, " + user["staffName"];
            cart2.SetCustomer(user);
            history13.SetCustomer(user);
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void btnMedicine_Click(object sender, EventArgs e)
        {
            panelSide.Height = btnCart.Height;
            panelSide.Top = btnCart.Top;
            Views.Try(cart2.Reload);
            cart2.Visible = true;
            history13.Visible = false;
            cart2.BringToFront();
        }

        private void btnHistory_Click(object sender, EventArgs e)
        {
            panelSide.Height = btnHistory.Height;
            panelSide.Top = btnHistory.Top;
            Views.Try(history13.Reload);
            cart2.Visible = false;
            history13.Visible = true;
            history13.BringToFront();
        }

        private void btnCart_Click(object sender, EventArgs e)
        {
            panelSide.Height = btnCart.Height;
            panelSide.Top = btnCart.Top;
            Views.Try(cart2.Reload);
            cart2.Visible = true;
            history13.Visible = false;
            cart2.BringToFront();
        }

    }
}
