using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using MySql.Data.MySqlClient;

namespace codmeis
{
    public partial class DashboardForm : Form
    {
        private DBConnection db = new DBConnection();

        private int selectedPlayerId = 0;
        private int selectedProgramId = 0;
        private int selectedMatchId = 0;
        private int selectedTournamentId = 0;

        public DashboardForm()
        {
            InitializeComponent();
            cmbMatchTeam1.SelectedIndexChanged += cmbMatchTeam1_SelectedIndexChanged;
            cmbMatchTeam2.SelectedIndexChanged += cmbMatchTeam2_SelectedIndexChanged;
            LoadDashboardData();
            LoadComboBoxes();

            btnDashboard.Click += (s, e) => LoadDashboardData();
        }

        // Dashboard top panel btns
        private void btnAbout_Click(object sender, EventArgs e)
        {
            AboutForm about = new AboutForm();
            about.Show();
        }

        private void btnUserManagement_Click(object sender, EventArgs e)
        {
            UserManagementForm umForm = new UserManagementForm();
            umForm.Show();
        }

        private void btnReports_Click(object sender, EventArgs e)
        {
            ReportForm report = new ReportForm();
            report.Show();
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {
            LoginForm login = new LoginForm();
            login.Show();
            this.Hide();
        }

        // Dashboard overview
        private void LoadDashboardData()
        {
            LoadStatsCards();

            LoadTournaments();
            LoadMatches();
            LoadPlayers();
            LoadPrograms();
        }

        private void LoadStatsCards()
        {
            lblPlayersCount.Text = db.ExecuteQuery("SELECT COUNT(*) FROM players").Rows[0][0].ToString();
            lblProgramsCount.Text = db.ExecuteQuery("SELECT COUNT(*) FROM programs").Rows[0][0].ToString();
            lblMatchesCount.Text = db.ExecuteQuery("SELECT COUNT(*) FROM matches").Rows[0][0].ToString();
            lblTournamentsCount.Text = db.ExecuteQuery("SELECT COUNT(*) FROM tournaments").Rows[0][0].ToString();
        }

        private void LoadComboBoxes()
        {
            // Load programs for team selection
            DataTable programs = db.ExecuteQuery("SELECT program_id, program_code FROM programs");
            cmbMatchTeam1.DataSource = programs;
            cmbMatchTeam1.DisplayMember = "program_code";
            cmbMatchTeam1.ValueMember = "program_id";
            cmbMatchTeam2.DataSource = programs;
            cmbMatchTeam2.DisplayMember = "program_code";
            cmbMatchTeam2.ValueMember = "program_id";
            cmbMatchWinner.DataSource = programs.Copy();
            cmbMatchWinner.DisplayMember = "program_code";
            cmbMatchWinner.ValueMember = "program_id";

            // Load programs for player registration
            cmbPlayerProgram.DataSource = programs.Copy();
            cmbPlayerProgram.DisplayMember = "program_code";
            cmbPlayerProgram.ValueMember = "program_id";

            // Load match selection combo for winner recording
            LoadMatchSelectionCombo();

            // Load tournaments for match scheduling
            DataTable tournaments = db.ExecuteQuery("SELECT tournament_id, tournament_name FROM tournaments");
            cmbMatchTournament.DataSource = tournaments;
            cmbMatchTournament.DisplayMember = "tournament_name";
            cmbMatchTournament.ValueMember = "tournament_id";
        }

        private void LoadTournaments(string searchTerm = "")
        {
            string query = @"SELECT 
                                tournament_id AS 'ID',
                                tournament_name AS 'Tournament Name',
                                semester AS 'Semester',
                                school_year AS 'School Year',
                                prize_pool AS 'Prize Pool'
                             FROM tournaments";

            if (!string.IsNullOrWhiteSpace(searchTerm))
                query += " WHERE tournament_name LIKE @search OR semester LIKE @search";

            query += " ORDER BY tournament_id";

            DataTable dt;
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                MySqlParameter[] param = { new MySqlParameter("@search", $"%{searchTerm}%") };
                dt = db.ExecuteQuery(query, param);
            }
            else
            {
                dt = db.ExecuteQuery(query);
            }

            dgvTournaments.DataSource = dt;

            if (dgvTournaments.Columns.Contains("Prize Pool"))
            {
                dgvTournaments.Columns["Prize Pool"].DefaultCellStyle.Format = "₱#,##0.00";
                dgvTournaments.Columns["Prize Pool"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
        }

        private void LoadMatches()
        {
            string query = @"SELECT 
                        m.match_id AS 'ID',
                        t.tournament_name AS 'Tournament',
                        p1.program_code AS 'Team 1',
                        p2.program_code AS 'Team 2',
                        DATE_FORMAT(m.match_date, '%Y-%m-%d') AS 'Match Date',
                        COALESCE(pw.program_code, 'TBD') AS 'Winner'
                     FROM matches m                     JOIN tournaments t ON m.tournament_id = t.tournament_id
                     JOIN programs p1 ON m.program1_id = p1.program_id
                     JOIN programs p2 ON m.program2_id = p2.program_id
                     LEFT JOIN programs pw ON m.winning_program_id = pw.program_id
                     ORDER BY m.match_date DESC";

            dgvMatches.DataSource = db.ExecuteQuery(query);

            // Color winner column
            if (dgvMatches.Columns.Contains("Winner"))
            {
                foreach (DataGridViewRow row in dgvMatches.Rows)
                {
                    if (row.Cells["Winner"].Value != null)
                    {
                        string winnerValue = row.Cells["Winner"].Value.ToString();

                        if (winnerValue != "TBD")
                        {
                            // Winner exists - Green and Bold
                            row.Cells["Winner"].Style.ForeColor = Color.Green;
                            row.Cells["Winner"].Style.Font = new Font("Arial", 9, FontStyle.Bold);
                        }
                        else
                        {
                            // No winner yet - Red and Italic
                            row.Cells["Winner"].Style.ForeColor = Color.Red;
                            row.Cells["Winner"].Style.Font = new Font("Arial", 9, FontStyle.Italic);
                        }
                    }
                }
            }
        }

        private void LoadPlayers(string searchTerm = "")
        {
            string query = @"SELECT 
                                p.player_id AS 'ID',
                                p.gamer_tag AS 'Gamer Tag',
                                pr.program_code AS 'Program',
                                p.year_level AS 'Year Level',
                                p.role AS 'Role'
                             FROM players p
                             JOIN programs pr ON p.program_id = pr.program_id";

            if (!string.IsNullOrWhiteSpace(searchTerm))
                query += " WHERE p.gamer_tag LIKE @search OR p.role LIKE @search OR pr.program_code LIKE @search";

            query += " ORDER BY p.player_id";

            DataTable dt;
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                MySqlParameter[] param = { new MySqlParameter("@search", $"%{searchTerm}%") };
                dt = db.ExecuteQuery(query, param);
            }
            else
            {
                dt = db.ExecuteQuery(query);
            }

            dgvPlayers.DataSource = dt;
        }

        private void LoadPrograms(string searchTerm = "")
        {
            string query = @"SELECT 
                                program_id AS 'ID',
                                program_code AS 'Code',
                                program_name AS 'Program Name',
                                college AS 'College'
                             FROM programs";

            if (!string.IsNullOrWhiteSpace(searchTerm))
                query += " WHERE program_code LIKE @search OR program_name LIKE @search OR college LIKE @search";

            query += " ORDER BY program_id";

            DataTable dt;
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                MySqlParameter[] param = { new MySqlParameter("@search", $"%{searchTerm}%") };
                dt = db.ExecuteQuery(query, param);
            }
            else
            {
                dt = db.ExecuteQuery(query);
            }

            dgvPrograms.DataSource = dt;
        }

        private void DashboardForm_Load(object sender, EventArgs e)
        {

        }


        //Tournaments tab
        private void ClearTournamentForm()
        {
            txtTournamentName.Clear();
            cmbSchoolYear.SelectedIndex = 0;
            txtSemester.Clear();
            txtPrizePool.Clear();
            selectedTournamentId = 0;
            lblTournamentSelectedId.Text = "Selected ID: None";
            btnTournamentUpdate.Enabled = false;
            btnTournamentDelete.Enabled = false;
            btnTournamentSave.Text = "SAVE";
        }

        private void btnTournamentAdd_Click(object sender, EventArgs e)
        {
            ClearTournamentForm();
            txtTournamentName.Focus();
            btnTournamentSave.Text = "SAVE";
        }

        private void btnTournamentUpdate_Click(object sender, EventArgs e)
        {
            if (selectedTournamentId == 0)
            {
                MessageBox.Show("Please select a tournament from the list first.", "No Selection", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            btnTournamentSave.Text = "UPDATE";
        }

        private void btnTournamentDelete_Click(object sender, EventArgs e)
        {
            if (selectedTournamentId == 0)
            {
                MessageBox.Show("Please select a tournament to delete.", "No Selection", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult confirm = MessageBox.Show("Delete this tournament? This will also delete related matches!", "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (confirm == DialogResult.Yes)
            {
                db.ExecuteNonQuery("DELETE FROM tournaments WHERE tournament_id = @id", new MySqlParameter[] { new MySqlParameter("@id", selectedTournamentId) });
                MessageBox.Show("Tournament deleted!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ClearTournamentForm();
                LoadTournaments();
                LoadStatsCards();
                LoadComboBoxes();
            }
        }

        private void txtTournamentSearch_TextChanged(object sender, EventArgs e)
        {
            LoadTournaments(txtTournamentSearch.Text);
        }

        private void btnTournamentSearch_Click(object sender, EventArgs e)
        {
            LoadTournaments(txtTournamentSearch.Text);
        }

        private void btnTournamentSave_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtTournamentName.Text))
            {
                MessageBox.Show("Please enter tournament name.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (selectedTournamentId == 0) // ADD
            {
                string query = @"INSERT INTO tournaments (tournament_name, semester, school_year, prize_pool) 
                                 VALUES (@name, @sem, @year, @prize)";
                MySqlParameter[] param = {
                    new MySqlParameter("@name", txtTournamentName.Text),
                    new MySqlParameter("@sem", txtSemester.Text),
                    new MySqlParameter("@year", cmbSchoolYear.Text),
                    new MySqlParameter("@prize", decimal.Parse(string.IsNullOrEmpty(txtPrizePool.Text) ? "0" : txtPrizePool.Text))
                };
                db.ExecuteNonQuery(query, param);
                MessageBox.Show("Tournament added successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else // UPDATE
            {
                string query = @"UPDATE tournaments SET 
                                 tournament_name = @name, 
                                 semester = @sem, 
                                 school_year = @year, 
                                 prize_pool = @prize 
                                 WHERE tournament_id = @id";
                MySqlParameter[] param = {
                    new MySqlParameter("@name", txtTournamentName.Text),
                    new MySqlParameter("@sem", txtSemester.Text),
                    new MySqlParameter("@year", cmbSchoolYear.Text),
                    new MySqlParameter("@prize", decimal.Parse(string.IsNullOrEmpty(txtPrizePool.Text) ? "0" : txtPrizePool.Text)),
                    new MySqlParameter("@id", selectedTournamentId)
                };
                db.ExecuteNonQuery(query, param);
                MessageBox.Show("Tournament updated successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            ClearTournamentForm();
            LoadTournaments();
            LoadStatsCards();
            LoadComboBoxes(); // Refresh combos for matches tab
        }

        private void dgvTournaments_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                DataGridViewRow row = dgvTournaments.Rows[e.RowIndex];
                selectedTournamentId = Convert.ToInt32(row.Cells["ID"].Value);
                txtTournamentName.Text = row.Cells["Tournament Name"].Value.ToString();
                txtSemester.Text = row.Cells["Semester"].Value.ToString();
                cmbSchoolYear.Text = row.Cells["School Year"].Value.ToString();
                txtPrizePool.Text = row.Cells["Prize Pool"].Value.ToString().Replace("₱", "").Replace(",", "");
                lblTournamentSelectedId.Text = $"Selected ID: {selectedTournamentId}";
                btnTournamentUpdate.Enabled = true;
                btnTournamentDelete.Enabled = true;
                btnTournamentSave.Text = "UPDATE";
            }
        }

        // Matches tab
        private void LoadMatchSelectionCombo()
        {
            string query = @"SELECT 
                        m.match_id, 
                        CONCAT('ID: ', m.match_id, ' - ', 
                               p1.program_code, ' vs ', p2.program_code, 
                               ' (', DATE_FORMAT(m.match_date, '%Y-%m-%d'), ') - Winner: ',
                               COALESCE(pw.program_code, 'TBD')) AS DisplayText
                     FROM matches m
                     JOIN programs p1 ON m.program1_id = p1.program_id
                     JOIN programs p2 ON m.program2_id = p2.program_id
                     LEFT JOIN programs pw ON m.winning_program_id = pw.program_id
                     ORDER BY m.match_date DESC";

            DataTable dt = db.ExecuteQuery(query);
            cmbMatchSelect.DataSource = dt;
            cmbMatchSelect.DisplayMember = "DisplayText";
            cmbMatchSelect.ValueMember = "match_id";
        }

        private void ClearMatchForm()
        {
            cmbMatchTournament.SelectedIndex = 0;
            if (cmbMatchTeam1.Items.Count > 0) cmbMatchTeam1.SelectedIndex = 0;
            if (cmbMatchTeam2.Items.Count > 1) cmbMatchTeam2.SelectedIndex = 1;
            dtpMatchDate.Value = DateTime.Now;
            if (cmbMatchSelect.Items.Count > 0) cmbMatchSelect.SelectedIndex = -1;
            if (cmbMatchWinner.Items.Count > 0) cmbMatchWinner.SelectedIndex = 0;

            selectedMatchId = 0;
            lblMatchSelectedId.Text = "Selected Match: None";
        }

        private void cmbMatchSelect_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cmbMatchSelect.SelectedItem != null)
            {
                DataRowView selected = (DataRowView)cmbMatchSelect.SelectedItem;

                selectedMatchId = Convert.ToInt32(selected["match_id"]);

                string displayText = selected["DisplayText"].ToString();

                if (!displayText.Contains("TBD"))
                {
                    int winnerStart = displayText.IndexOf("Winner: ") + 8;
                    string winner = displayText.Substring(winnerStart);
                    cmbMatchWinner.Text = winner;
                }

                lblMatchSelectedId.Text = $"Selected Match: ID {selectedMatchId}";
            }
        }

        private void btnMatchRecordWinner_Click(object sender, EventArgs e)
        {
            int matchId = selectedMatchId;

            if (matchId == 0 && cmbMatchSelect.SelectedValue != null)
            {
                matchId = Convert.ToInt32(cmbMatchSelect.SelectedValue);
            }

            if (matchId == 0)
            {
                MessageBox.Show("Please select a match from the list first.", "No Selection",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (cmbMatchWinner.SelectedValue == null)
            {
                MessageBox.Show("Please select a winner.", "No Winner Selected",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string checkQuery = "SELECT winning_program_id FROM matches WHERE match_id = @id";
            MySqlParameter[] checkParam = { new MySqlParameter("@id", matchId) };
            DataTable dt = db.ExecuteQuery(checkQuery, checkParam);

            if (dt.Rows.Count > 0 && dt.Rows[0]["winning_program_id"] != DBNull.Value)
            {
                DialogResult confirm = MessageBox.Show("This match already has a winner. Overwrite?",
                    "Warning", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (confirm != DialogResult.Yes)
                    return;
            }

            string query = "UPDATE matches SET winning_program_id = @winner WHERE match_id = @id";
            MySqlParameter[] param = {
        new MySqlParameter("@winner", cmbMatchWinner.SelectedValue),
        new MySqlParameter("@id", matchId)
    };

            db.ExecuteNonQuery(query, param);
            MessageBox.Show("Winner recorded successfully!", "Success",
                MessageBoxButtons.OK, MessageBoxIcon.Information);

            LoadMatches();
            LoadMatchSelectionCombo();
            ClearMatchForm();
        }

        private void dtpMatchDate_ValueChanged(object sender, EventArgs e)
        {

        }

        private void btnMatchSchedule_Click(object sender, EventArgs e)
        {
            if (cmbMatchTeam1.SelectedValue == cmbMatchTeam2.SelectedValue)
            {
                MessageBox.Show("Team 1 and Team 2 cannot be the same!", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string query = @"INSERT INTO matches (tournament_id, program1_id, program2_id, match_date) 
                     VALUES (@tour, @t1, @t2, @date)";
            MySqlParameter[] param = {
        new MySqlParameter("@tour", cmbMatchTournament.SelectedValue),
        new MySqlParameter("@t1", cmbMatchTeam1.SelectedValue),
        new MySqlParameter("@t2", cmbMatchTeam2.SelectedValue),
        new MySqlParameter("@date", dtpMatchDate.Value)
    };

            db.ExecuteNonQuery(query, param);
            MessageBox.Show("Match scheduled successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

            LoadMatches();
            LoadMatchSelectionCombo();
            LoadStatsCards();
            ClearMatchForm();
        }

        private void dgvMatches_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                DataGridViewRow row = dgvMatches.Rows[e.RowIndex];

                selectedMatchId = Convert.ToInt32(row.Cells["ID"].Value);

                string team1 = row.Cells["Team 1"].Value.ToString();
                string team2 = row.Cells["Team 2"].Value.ToString();
                string currentWinner = row.Cells["Winner"].Value.ToString();

                lblMatchSelectedId.Text = $"Selected Match: ID {selectedMatchId} | {team1} vs {team2}";

                if (cmbMatchSelect != null && cmbMatchSelect.Items.Count > 0)
                {
                    for (int i = 0; i < cmbMatchSelect.Items.Count; i++)
                    {
                        DataRowView item = cmbMatchSelect.Items[i] as DataRowView;
                        if (item != null && Convert.ToInt32(item["match_id"]) == selectedMatchId)
                        {
                            cmbMatchSelect.SelectedIndex = i;
                            break;
                        }
                    }
                }

                if (currentWinner != "TBD" && cmbMatchWinner != null)
                {
                    cmbMatchWinner.Text = currentWinner;
                }
            }
        }


        // Players tab
        private void ClearPlayerForm()
        {
            txtGamerTag.Clear();
            cmbPlayerProgram.SelectedIndex = 0;
            txtYearLevel.Clear();
            cmbPlayerRole.SelectedIndex = 0;
            selectedPlayerId = 0;
            lblPlayerSelectedId.Text = "Selected ID: None";
            btnPlayerUpdate.Enabled = false;
            btnPlayerDelete.Enabled = false;
            btnPlayerSave.Text = "SAVE";
        }

        private void btnPlayerAdd_Click(object sender, EventArgs e)
        {
            ClearPlayerForm();
            txtGamerTag.Focus();
            btnPlayerSave.Text = "SAVE";
        }

        private void btnPlayerUpdate_Click(object sender, EventArgs e)
        {
            if (selectedPlayerId == 0)
            {
                MessageBox.Show("Please select a player from the list first.", "No Selection",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            btnPlayerSave.Text = "UPDATE";
        }

        private void btnPlayerDelete_Click(object sender, EventArgs e)
        {
            if (selectedProgramId == 0)
            {
                MessageBox.Show("Please select a program to delete.", "No Selection",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult confirm = MessageBox.Show("Delete this program? This will also affect related players and matches!",
                "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (confirm == DialogResult.Yes)
            {
                db.ExecuteNonQuery("DELETE FROM programs WHERE program_id = @id",
                    new MySqlParameter[] { new MySqlParameter("@id", selectedProgramId) });
                MessageBox.Show("Program deleted!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ClearProgramForm();
                LoadPrograms();
                LoadStatsCards();
                LoadComboBoxes();
            }
        }

        private void txtPlayerSearch_TextChanged(object sender, EventArgs e)
        {
            LoadPlayers(txtPlayerSearch.Text);
        }

        private void btnPlayerSearch_Click(object sender, EventArgs e)
        {
            LoadPlayers(txtPlayerSearch.Text);
        }

        private void btnPlayerSave_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtGamerTag.Text))
            {
                MessageBox.Show("Please enter gamer tag.", "Validation Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (string.IsNullOrEmpty(txtYearLevel.Text))
            {
                MessageBox.Show("Please enter year level.", "Validation Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (selectedPlayerId == 0) // ADD
            {
                string query = @"INSERT INTO players (gamer_tag, program_id, year_level, role) 
                         VALUES (@tag, @prog, @year, @role)";
                MySqlParameter[] param = {
            new MySqlParameter("@tag", txtGamerTag.Text),
            new MySqlParameter("@prog", cmbPlayerProgram.SelectedValue),
            new MySqlParameter("@year", txtYearLevel.Text),
            new MySqlParameter("@role", cmbPlayerRole.Text)
        };
                db.ExecuteNonQuery(query, param);
                MessageBox.Show("Player added successfully!", "Success",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else // UPDATE
            {
                string query = @"UPDATE players SET 
                         gamer_tag = @tag, 
                         program_id = @prog, 
                         year_level = @year, 
                         role = @role 
                         WHERE player_id = @id";
                MySqlParameter[] param = {
            new MySqlParameter("@tag", txtGamerTag.Text),
            new MySqlParameter("@prog", cmbPlayerProgram.SelectedValue),
            new MySqlParameter("@year", txtYearLevel.Text),
            new MySqlParameter("@role", cmbPlayerRole.Text),
            new MySqlParameter("@id", selectedPlayerId)
        };
                db.ExecuteNonQuery(query, param);
                MessageBox.Show("Player updated successfully!", "Success",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            ClearPlayerForm();
            LoadPlayers();
            LoadStatsCards();
        }

        private void dgvPlayers_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                DataGridViewRow row = dgvPlayers.Rows[e.RowIndex];
                selectedPlayerId = Convert.ToInt32(row.Cells["ID"].Value);
                txtGamerTag.Text = row.Cells["Gamer Tag"].Value.ToString();
                cmbPlayerProgram.Text = row.Cells["Program"].Value.ToString();
                txtYearLevel.Text = row.Cells["Year Level"].Value.ToString();
                cmbPlayerRole.Text = row.Cells["Role"].Value.ToString();
                lblPlayerSelectedId.Text = $"Selected ID: {selectedPlayerId}";
                btnPlayerUpdate.Enabled = true;
                btnPlayerDelete.Enabled = true;
                btnPlayerSave.Text = "UPDATE";
            }
        }


        // Teams/Programs tab
        private void ClearProgramForm()
        {
            txtProgramCode.Clear();
            txtProgramName.Clear();
            txtCollege.Clear();
            selectedProgramId = 0;
            lblProgramSelectedId.Text = "Selected ID: None";
            btnProgramUpdate.Enabled = false;
            btnProgramDelete.Enabled = false;
            btnProgramSave.Text = "SAVE";
        }

        private void btnProgramAdd_Click(object sender, EventArgs e)
        {
            ClearProgramForm();
            txtProgramCode.Focus();
            btnProgramSave.Text = "SAVE";
        }

        private void btnProgramUpdate_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtProgramCode.Text))
            {
                MessageBox.Show("Please enter program code.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (string.IsNullOrEmpty(txtProgramName.Text))
            {
                MessageBox.Show("Please enter program name.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (selectedProgramId == 0) // ADD
            {
                string query = @"INSERT INTO programs (program_code, program_name, college) 
                                 VALUES (@code, @name, @college)";
                MySqlParameter[] param = {
                    new MySqlParameter("@code", txtProgramCode.Text),
                    new MySqlParameter("@name", txtProgramName.Text),
                    new MySqlParameter("@college", txtCollege.Text)
                };
                db.ExecuteNonQuery(query, param);
                MessageBox.Show("Program added successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else // UPDATE
            {
                string query = @"UPDATE programs SET 
                                 program_code = @code, 
                                 program_name = @name, 
                                 college = @college 
                                 WHERE program_id = @id";
                MySqlParameter[] param = {
                    new MySqlParameter("@code", txtProgramCode.Text),
                    new MySqlParameter("@name", txtProgramName.Text),
                    new MySqlParameter("@college", txtCollege.Text),
                    new MySqlParameter("@id", selectedProgramId)
                };
                db.ExecuteNonQuery(query, param);
                MessageBox.Show("Program updated successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            ClearProgramForm();
            LoadPrograms();
            LoadStatsCards();
            LoadComboBoxes(); // Refresh combos for other tabs
        }

        private void btnProgramDelete_Click(object sender, EventArgs e)
        {

        }

        private void txtProgramSearch_TextChanged(object sender, EventArgs e)
        {
            LoadPrograms(txtProgramSearch.Text);
        }

        private void btnProgramSearch_Click(object sender, EventArgs e)
        {
            LoadPrograms(txtProgramSearch.Text);
        }

        private void btnProgramSave_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtProgramCode.Text))
            {
                MessageBox.Show("Please enter program code.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (string.IsNullOrEmpty(txtProgramName.Text))
            {
                MessageBox.Show("Please enter program name.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (selectedProgramId == 0) // ADD
            {
                string query = @"INSERT INTO programs (program_code, program_name, college) 
                                 VALUES (@code, @name, @college)";
                MySqlParameter[] param = {
                    new MySqlParameter("@code", txtProgramCode.Text),
                    new MySqlParameter("@name", txtProgramName.Text),
                    new MySqlParameter("@college", txtCollege.Text)
                };
                db.ExecuteNonQuery(query, param);
                MessageBox.Show("Program added successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else // UPDATE
            {
                string query = @"UPDATE programs SET 
                                 program_code = @code, 
                                 program_name = @name, 
                                 college = @college 
                                 WHERE program_id = @id";
                MySqlParameter[] param = {
                    new MySqlParameter("@code", txtProgramCode.Text),
                    new MySqlParameter("@name", txtProgramName.Text),
                    new MySqlParameter("@college", txtCollege.Text),
                    new MySqlParameter("@id", selectedProgramId)
                };
                db.ExecuteNonQuery(query, param);
                MessageBox.Show("Program updated successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            ClearProgramForm();
            LoadPrograms();
            LoadStatsCards();
            LoadComboBoxes(); // Refresh combos for other tabs
        }

        private void dgvPrograms_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                DataGridViewRow row = dgvPrograms.Rows[e.RowIndex];
                selectedProgramId = Convert.ToInt32(row.Cells["ID"].Value);
                txtProgramCode.Text = row.Cells["Code"].Value.ToString();
                txtProgramName.Text = row.Cells["Program Name"].Value.ToString();
                txtCollege.Text = row.Cells["College"].Value.ToString();
                lblProgramSelectedId.Text = $"Selected ID: {selectedProgramId}";
                btnProgramUpdate.Enabled = true;
                btnProgramDelete.Enabled = true;
                btnProgramSave.Text = "UPDATE";
            }
        }

        private void cmbMatchTeam1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cmbMatchTeam1.SelectedValue != null && cmbMatchTeam2.SelectedValue != null &&
        cmbMatchTeam1.SelectedValue == cmbMatchTeam2.SelectedValue)
            {
                int newIndex = (cmbMatchTeam2.SelectedIndex + 1) % cmbMatchTeam2.Items.Count;
                cmbMatchTeam2.SelectedIndex = newIndex;
            }
        }

        private void cmbMatchTeam2_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (cmbMatchTeam1.SelectedValue != null && cmbMatchTeam2.SelectedValue != null &&
        cmbMatchTeam1.SelectedValue == cmbMatchTeam2.SelectedValue)
            {
                int newIndex = (cmbMatchTeam1.SelectedIndex + 1) % cmbMatchTeam1.Items.Count;
                cmbMatchTeam1.SelectedIndex = newIndex;
            }
        }

        private void btnDashboard_Click(object sender, EventArgs e)
        {

        }
    }
}
