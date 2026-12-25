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
    public partial class Main : Form
    {
        

        private Shop shop;

        public Main()
        {
            InitializeComponent();
            txtLoggedPerson.Enabled = true;
            txtLoggedPerson.ReadOnly = true;
            txtLoggedPerson.TabStop = false;
            txtLoggedPerson.BackColor = Views.Header;
            txtLoggedPerson.ForeColor = Views.Page;
            foreach (Control page in new Control[] { employee1, history1, medicine1 })
            {
                page.Bounds = new Rectangle(panel1.Right + 8, panel2.Bottom + 8,
                    ClientSize.Width - panel1.Width - 16, ClientSize.Height - panel2.Height - 16);
                page.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top | AnchorStyles.Bottom;
            }
            panelSide.Height = btnEmployee.Height;
            panelSide.Top = btnEmployee.Top;
            employee1.Visible = true;
            history1.Visible = false;
            medicine1.Visible = false;
            employee1.BringToFront();
        }

        public Main(DataRow user) : this()
        {
            shop = new Shop(user);
            Text = btnOfficer.Text = user["type"].ToString();
            txtLoggedPerson.Text = "Welcome, " + user["staffName"];
            if (btnOfficer.Text == "Super Admin")
                employee1.LoadAccounts(user);
            else
            {
                btnEmployee.Visible = employee1.Visible = false;
                btnHistory.Top = btnMedicine.Top;
                btnMedicine.Top = btnEmployee.Top;
                btnMedicine_Click(this, EventArgs.Empty);
            }
        }

        private void btnEmployee_Click(object sender, EventArgs e)
        {
            panelSide.Height = btnEmployee.Height;
            panelSide.Top = btnEmployee.Top;
            employee1.Visible = true;
            history1.Visible = false;
            medicine1.Visible = false;
            employee1.BringToFront();
        }

        private void btnMedicine_Click(object sender, EventArgs e)
        {
            panelSide.Height = btnMedicine.Height;
            panelSide.Top = btnMedicine.Top;
            Views.Try(() => medicine1.Open(shop));
            employee1.Visible = false;
            history1.Visible = false;
            medicine1.Visible = true;
            medicine1.BringToFront();
        }

        private void btnHistory_Click(object sender, EventArgs e)
        {
            panelSide.Height = btnHistory.Height;
            panelSide.Top = btnHistory.Top;
            Views.Try(() => history1.Open(shop));
            employee1.Visible = false;
            history1.Visible = true;
            medicine1.Visible = false;
            history1.BringToFront();
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }
    }
}
