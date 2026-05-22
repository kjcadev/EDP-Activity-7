using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace codmeis
{
    public partial class UserManagementForm : Form
    {
        private DBConnection db = new DBConnection();

        private int selectedUserId = 0;
        public UserManagementForm()
        {
            InitializeComponent();
            LoadUsers();

            this.btnClear.DialogResult = DialogResult.None;
        }

        private void UserManagementForm_Load(object sender, EventArgs e)
        {

        }

        // load users from db
        private void LoadUsers(string searchTerm = "")
        {
            string query = @"SELECT 
                        user_id, 
                        username, 
                        email, 
                        full_name, 
                        user_role, 
                        is_active, 
                        created_at
                     FROM users";

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                query += @" WHERE 
                        CAST(user_id AS CHAR) LIKE @search
                        OR username LIKE @search
                        OR email LIKE @search
                        OR user_role LIKE @search";
            }

            query += " ORDER BY user_id";

            DataTable dt;

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                MySqlParameter[] parameters =
                {
            new MySqlParameter("@search", $"%{searchTerm}%")
        };

                dt = db.ExecuteQuery(query, parameters);
            }
            else
            {
                dt = db.ExecuteQuery(query);
            }

            dgvUsers.DataSource = dt;
        }

        private void lblFullName_Click(object sender, EventArgs e)
        {

        }
        
        // search function
        private void btnSearch_Click(object sender, EventArgs e)
        {
            LoadUsers(txtSearch.Text);
        }

        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
            LoadUsers(txtSearch.Text);
        }

        // add new user
        private void btnAdd_Click(object sender, EventArgs e)
        {
            // Validation
            if (string.IsNullOrEmpty(txtUsername.Text))
            {
                MessageBox.Show("Please enter a username.", "Validation Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtUsername.Focus();
                return;
            }

            if (txtPassword.Text != txtConfirmPassword.Text)
            {
                MessageBox.Show("Passwords do not match.", "Validation Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtPassword.Focus();
                return;
            }

            if (string.IsNullOrEmpty(txtPassword.Text))
            {
                MessageBox.Show("Please enter a password.", "Validation Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtPassword.Focus();
                return;
            }

            if (txtPassword.Text.Length < 6)
            {
                MessageBox.Show("Password must be at least 6 characters.", "Validation Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtPassword.Focus();
                return;
            }

            if (string.IsNullOrEmpty(txtFullName.Text))
            {
                MessageBox.Show("Please enter full name.", "Validation Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtFullName.Focus();
                return;
            }

            if (string.IsNullOrEmpty(txtEmail.Text))
            {
                MessageBox.Show("Please enter email address.", "Validation Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtEmail.Focus();
                return;
            }

            // insert new user
            string query = @"INSERT INTO users (username, password, email, full_name, user_role, is_active) 
                             VALUES (@username, @password, @email, @fullname, @role, @active)";

            MySqlParameter[] parameters = {
                new MySqlParameter("@username", txtUsername.Text.Trim()),
                new MySqlParameter("@password", txtPassword.Text),
                new MySqlParameter("@email", txtEmail.Text.Trim()),
                new MySqlParameter("@fullname", txtFullName.Text.Trim()),
                new MySqlParameter("@role", cmbRole.SelectedItem.ToString()),
                new MySqlParameter("@active", cmbStatus.SelectedIndex == 0 ? 1 : 0)
            };

            try
            {
                int result = db.ExecuteNonQuery(query, parameters);
                if (result > 0)
                {
                    MessageBox.Show($"User '{txtUsername.Text}' has been added successfully!",
                        "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    btnClear_Click(null, null);
                    LoadUsers();
                }
            }
            catch (Exception ex)
            {
                if (ex.Message.Contains("Duplicate entry"))
                {
                    MessageBox.Show("Username or email already exists. Please use a different one.",
                        "Duplicate Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                else
                {
                    MessageBox.Show($"Error: {ex.Message}", "Database Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
        
        // update user
        private void btnUpdate_Click(object sender, EventArgs e)
        {
            if (selectedUserId == 0)
            {
                MessageBox.Show("Please select a user from the list to update.",
                    "No Selection", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string query = @"UPDATE users SET 
                             email = @email, 
                             full_name = @fullname, 
                             user_role = @role, 
                             is_active = @active,
                             updated_at = NOW()";

            if (!string.IsNullOrEmpty(txtPassword.Text))
            {
                if (txtPassword.Text != txtConfirmPassword.Text)
                {
                    MessageBox.Show("Passwords do not match.", "Validation Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                query += ", password = @password";
            }

            query += " WHERE user_id = @user_id";

            var parameters = new System.Collections.Generic.List<MySqlParameter>();
            parameters.Add(new MySqlParameter("@email", txtEmail.Text.Trim()));
            parameters.Add(new MySqlParameter("@fullname", txtFullName.Text.Trim()));
            parameters.Add(new MySqlParameter("@role", cmbRole.SelectedItem.ToString()));
            parameters.Add(new MySqlParameter("@active", cmbStatus.SelectedIndex == 0 ? 1 : 0));
            parameters.Add(new MySqlParameter("@user_id", selectedUserId));

            if (!string.IsNullOrEmpty(txtPassword.Text))
            {
                parameters.Add(new MySqlParameter("@password", txtPassword.Text));
            }

            try
            {
                int result = db.ExecuteNonQuery(query, parameters.ToArray());
                if (result > 0)
                {
                    MessageBox.Show("User account has been updated successfully!",
                        "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    btnClear_Click(null, null);
                    LoadUsers();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error: {ex.Message}", "Database Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // clear form
        private void btnClear_Click(object sender, EventArgs e)
        {
            txtUsername.Clear();
            txtPassword.Clear();
            txtConfirmPassword.Clear();
            txtFullName.Clear();
            txtEmail.Clear();
            cmbRole.SelectedIndex = 0;  // default to Viewer
            cmbStatus.SelectedIndex = 0; // default to Active

            txtUsername.Enabled = true;
            
            selectedUserId = 0;
            lblSelectedId.Text = "Selected ID: None";

            btnUpdate.Enabled = false;
            btnDeactive.Enabled = false;
            btnActive.Enabled = false;

            txtUsername.Focus();
        }

        // select user from dgv
        private void dgvUsers_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                DataGridViewRow row = dgvUsers.Rows[e.RowIndex];

                selectedUserId = Convert.ToInt32(row.Cells["user_id"].Value);

                // fill form with selected user data
                txtUsername.Text = row.Cells["username"].Value.ToString();
                txtFullName.Text = row.Cells["full_name"].Value.ToString();
                txtEmail.Text = row.Cells["email"].Value.ToString();

                cmbRole.SelectedItem =
                    row.Cells["user_role"].Value.ToString();

                bool isActive =
                    Convert.ToBoolean(row.Cells["is_active"].Value);

                cmbStatus.SelectedIndex = isActive ? 0 : 1;

                // clear password fields
                txtPassword.Text = "";
                txtConfirmPassword.Text = "";

                // disable username editing
                txtUsername.Enabled = false;

                // update selected label
                lblSelectedId.Text =
                    $"Selected ID: {selectedUserId} | User: {txtUsername.Text}";

                // enable buttons
                btnUpdate.Enabled = true;
                btnDeactive.Enabled = isActive;
                btnActive.Enabled = !isActive;
            }
        }

        // activate user
        private void btnActive_Click(object sender, EventArgs e)
        {
            if (selectedUserId == 0)
            {
                MessageBox.Show("Please select a user to activate.",
                    "No Selection", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult result = MessageBox.Show(
                "Are you sure you want to ACTIVATE this user account?\n\n" +
                "Activated users will be able to login.",
                "Confirm Activation",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                string query = "UPDATE users SET is_active = 1, updated_at = NOW() WHERE user_id = @user_id";
                MySqlParameter[] parameters = { new MySqlParameter("@user_id", selectedUserId) };

                db.ExecuteNonQuery(query, parameters);
                MessageBox.Show("User account has been activated.",
                    "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                LoadUsers();
                btnClear_Click(null, null);
            }
        }

        // deactivate user
        private void btnDeactive_Click(object sender, EventArgs e)
        {
            if (selectedUserId == 0)
            {
                MessageBox.Show("Please select a user to deactivate.",
                    "No Selection", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // don't allow deactivating your own account
            if (selectedUserId == UserSession.UserID)
            {
                MessageBox.Show("You cannot deactivate your own account.",
                    "Action Not Allowed", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult result = MessageBox.Show(
                "Are you sure you want to DEACTIVATE this user account?\n\n" +
                "Deactivated users will not be able to login.",
                "Confirm Deactivation",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                string query = "UPDATE users SET is_active = 0, updated_at = NOW() WHERE user_id = @user_id";
                MySqlParameter[] parameters = { new MySqlParameter("@user_id", selectedUserId) };

                db.ExecuteNonQuery(query, parameters);
                MessageBox.Show("User account has been deactivated.",
                    "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                LoadUsers();
                btnClear_Click(null, null);
            }
        }

        private void btnRefresh_Click(object sender, EventArgs e)
        {
            txtSearch.Clear();
            LoadUsers();
        }

        private void lblSelectedId_Click(object sender, EventArgs e)
        {

        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

        private void dgvUsers_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void lblTitle_Click(object sender, EventArgs e)
        {

        }

        private void label2_Click(object sender, EventArgs e)
        {

        }
    }
}
