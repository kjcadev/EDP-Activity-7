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
    public partial class PassRecoveryForm : Form
    {
        DBConnection db = new DBConnection();
        public PassRecoveryForm()
        {
            InitializeComponent();
        }

        private void lblTitle_Click(object sender, EventArgs e)
        {

        }

        private void PasswordRecoveryForm_Load(object sender, EventArgs e)
        {

        }

        private void lblUsername_Click(object sender, EventArgs e)
        {

        }

        private void txtEmail_TextChanged(object sender, EventArgs e)
        {

        }


        private void btnBack_Click(object sender, EventArgs e)
        {
            LoginForm login = new LoginForm();
            login.Show();
            this.Hide();
        }

        private void btnSubmit_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtEmail.Text))
            {
                MessageBox.Show("Please enter your email address.", "Validation Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!IsValidEmail(txtEmail.Text))
            {
                MessageBox.Show("Please enter a valid email address (e.g., name@codm.com).",
                    "Invalid Email Format",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // check if email exists
            string checkQuery = "SELECT user_id, username FROM users WHERE email = @email";
            MySqlParameter[] checkParams = {
                new MySqlParameter("@email", txtEmail.Text.Trim())
            };

            DataTable dt = db.ExecuteQuery(checkQuery, checkParams);

            if (dt.Rows.Count > 0)
            {
                int userId = Convert.ToInt32(dt.Rows[0]["user_id"]);
                string username = dt.Rows[0]["username"].ToString();

                // generate default password: username + "123"
                string defaultPassword = username + "123";

                // confirm with user before resetting
                DialogResult confirmResult = MessageBox.Show(
                    $"Account found: {username}\n\n" +
                    $"Your password will be reset to:\n" +
                    $"{defaultPassword}\n\n" +
                    $"Do you want to continue?",
                    "Reset Password Confirmation",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (confirmResult == DialogResult.Yes)
                {
                    // update password to default
                    string updateQuery = "UPDATE users SET password = @password, updated_at = NOW() WHERE user_id = @userId";
                    MySqlParameter[] updateParams = {
                        new MySqlParameter("@password", defaultPassword),
                        new MySqlParameter("@userId", userId)
                    };

                    int result = db.ExecuteNonQuery(updateQuery, updateParams);

                    if (result > 0)
                    {
                        MessageBox.Show(
                            $"Password has been reset successfully!\n\n" +
                            $"Username: {username}\n" +
                            $"New Password: {defaultPassword}\n\n" +
                            $"Please login with your new password.",
                            "Password Reset Successful",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);

                        LoginForm login = new LoginForm();
                        login.Show();
                        this.Close();
                    }
                    else
                    {
                        MessageBox.Show("An error occurred while resetting the password. Please try again.",
                            "Reset Failed",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show("No account found with this email address.\n\nPlease check your email and try again.",
                    "Email Not Found",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
        }


        private bool IsValidEmail(string email)
        {
            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                return addr.Address == email;
            }
            catch
            {
                return false;
            }
        }
    }
}
