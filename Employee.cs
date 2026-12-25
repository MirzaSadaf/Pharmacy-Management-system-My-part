using System;
using System.Data;
using System.Linq;
using System.Windows.Forms;

namespace WFAPharmacyManagement
{
    public partial class Employee : UserControl
    {
        private DataRow currentUser;
        private DataRow selected;

        public Employee()
        {
            InitializeComponent();
            BackColor = Views.Page;
            Views.StyleGrid(dgvStaff);
            Views.StyleButton(btnSave);
            Views.StyleButton(btnClear);
            Views.StyleButton(btnDelete);
            Views.StyleButton(btnShowDetails);
            dgvStaff.AutoGenerateColumns = false;
            txtMobile.MaxLength = 32;
            cmbGender.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbType.SelectedIndex = 0;
        }

        public void LoadAccounts(DataRow user)
        {
            currentUser = user;
            PopulateGridView();
        }

        private void PopulateGridView()
        {
            if (currentUser == null || currentUser["type"].ToString() != "Super Admin") return;
            dgvStaff.DataSource = DataAccess.Search(DataAccess.Users, "staffName", txtSearch.Text);
        }

        private void ClearAll()
        {
            selected = null;
            txtStaffId.ReadOnly = false;
            txtStaffId.Clear();
            txtStaffName.Clear();
            txtPassword.Clear();
            txtMobile.Clear();
            cmbGender.SelectedIndex = -1;
            cmbType.Items.Remove("Super Admin");
            cmbType.Enabled = true;
            cmbType.SelectedIndex = 0;
            txtSearch.Clear();
            PopulateGridView();
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            if (currentUser == null || currentUser["type"].ToString() != "Super Admin") return;
            string id = txtStaffId.Text.Trim();
            string name = txtStaffName.Text.Trim();
            string passwordText = txtPassword.Text;
            bool keepPassword = selected != null && passwordText.Length == 0;
            if (!DataAccess.ValidAccount(id, name, passwordText, keepPassword)) return;
            if (selected == null && DataAccess.Users.Rows.Contains(id))
            {
                MessageBox.Show("That user ID is already taken.");
                return;
            }

            string role = selected == currentUser ? "Super Admin" : cmbType.Text;
            if (selected != null && role != selected["type"].ToString() && selected["type"].ToString()=="Admin")
            {
                MessageBox.Show("Keep shop accounts as Admin to preserve shop ownership.");
                return;
            }
            string hash = keepPassword ? selected["passwordHash"].ToString() : DataAccess.HashPassword(passwordText);
            DataRow row = selected ?? DataAccess.Users.NewRow();
            row.ItemArray = new object[] { id, name, hash, txtMobile.Text.Trim(), role, cmbGender.Text };
            if (selected == null) DataAccess.Users.Rows.Add(row);
            if (DataAccess.Save())
            {
                ClearAll();
                MessageBox.Show("Account saved.");
            }
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (currentUser == null || currentUser["type"].ToString() != "Super Admin" || dgvStaff.CurrentRow == null) return;
            DataRow row = ((DataRowView)dgvStaff.CurrentRow.DataBoundItem).Row;
            if (row == currentUser)
            {
                MessageBox.Show("You cannot delete your own account.");
                return;
            }
            if (MessageBox.Show("Delete " + row["staffId"] + "?", "Accounts", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            row.Delete();
            if (DataAccess.Save()) ClearAll();
        }

        private void dgvStaff_DoubleClick(object sender, EventArgs e)
        {
            if (dgvStaff.CurrentRow == null) return;
            selected = ((DataRowView)dgvStaff.CurrentRow.DataBoundItem).Row;
            txtStaffId.ReadOnly = true;
            txtStaffId.Text = selected["staffId"].ToString();
            txtStaffName.Text = selected["staffName"].ToString();
            txtPassword.Clear();
            txtMobile.Text = selected["mobile"].ToString();
            cmbType.Items.Remove("Super Admin");
            if (selected == currentUser) cmbType.Items.Add("Super Admin");
            cmbType.Enabled = selected != currentUser;
            cmbType.SelectedItem = selected["type"].ToString();
            cmbGender.Text = selected["gender"].ToString();
        }

        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
            PopulateGridView();
        }

        private void btnShowDetails_Click(object sender, EventArgs e)
        {
            txtSearch.Clear();
            PopulateGridView();
        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            ClearAll();
        }
    }
}
