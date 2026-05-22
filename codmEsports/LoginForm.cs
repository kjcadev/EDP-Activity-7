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
    public partial class LoginForm : Form
    {
        DBConnection db = new DBConnection();

        public LoginForm()
        {
            InitializeComponent();
        }

        private void lblTitle_Click(object sender, EventArgs e)
        {

        }

        private void btnLogin_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtUsername.Text) || string.IsNullOrEmpty(txtPassword.Text))
            {
                MessageBox.Show("Please enter username and password!", "Warning",
                         MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string query = "SELECT user_id, full_name, user_role FROM users " +
                          "WHERE username = @username AND password = @password AND is_active = 1";

            MySqlParameter[] parameters = {
                new MySqlParameter("@username", txtUsername.Text),
                new MySqlParameter("@password", txtPassword.Text)
            };

            var dt = db.ExecuteQuery(query, parameters);

            if (dt.Rows.Count > 0)
            {
                UserSession.UserID = Convert.ToInt32(dt.Rows[0]["user_id"]);
                UserSession.FullName = dt.Rows[0]["full_name"].ToString();
                UserSession.UserRole = dt.Rows[0]["user_role"].ToString();
                UserSession.Username = txtUsername.Text;

                MessageBox.Show($"Welcome, {UserSession.FullName}!", "Login Successful",
                              MessageBoxButtons.OK, MessageBoxIcon.Information);

                DashboardForm dashboard = new DashboardForm();
                dashboard.Show();
                this.Hide();
            }
            else
            {
                MessageBox.Show("Invalid username or password!", "Login Failed",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void linkForgot_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            PassRecoveryForm recoveryForm = new PassRecoveryForm();
            recoveryForm.Show();
            this.Hide();
        }

        private void txtUsername_TextChanged(object sender, EventArgs e)
        {

        }
    }
}
