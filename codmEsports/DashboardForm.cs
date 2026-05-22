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

            // Load programs for player registration
            cmbPlayerProgram.DataSource = programs.Copy();
            cmbPlayerProgram.DisplayMember = "program_code";
            cmbPlayerProgram.ValueMember = "program_id";

            // Load tournaments for match scheduling
            DataTable tournaments = db.ExecuteQuery("SELECT tournament_id, tournament_name FROM tournaments");
            cmbMatchTournament.DataSource = tournaments;
            cmbMatchTournament.DisplayMember = "tournament_name";
            cmbMatchTournament.ValueMember = "tournament_id";
            cmbMatchTournament.DropDownStyle = ComboBoxStyle.DropDownList;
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

        private void LoadMatches(string searchTerm = "")
        {
            string query = @"SELECT 
                        m.match_id AS 'ID',
                        t.tournament_name AS 'Tournament',
                        p1.program_code AS 'Team 1',
                        p2.program_code AS 'Team 2',
                        DATE_FORMAT(m.match_date, '%Y-%m-%d') AS 'Match Date',
                        COALESCE(pw.program_code, 'TBD') AS 'Winner'
                     FROM matches m
                     JOIN tournaments t ON m.tournament_id = t.tournament_id
                     JOIN programs p1 ON m.program1_id = p1.program_id
                     JOIN programs p2 ON m.program2_id = p2.program_id
                     LEFT JOIN programs pw ON m.winning_program_id = pw.program_id";

            if (!string.IsNullOrWhiteSpace(searchTerm))
                query += " WHERE t.tournament_name LIKE @search OR p1.program_code LIKE @search OR p2.program_code LIKE @search";

            query += " ORDER BY m.match_date DESC";

            DataTable dt;
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                MySqlParameter[] param = { new MySqlParameter("@search", $"%{searchTerm}%") };
                dt = db.ExecuteQuery(query, param);
            }
            else
                dt = db.ExecuteQuery(query);

            dgvMatches.DataSource = dt;

            // Colour winner column
            if (dgvMatches.Columns.Contains("Winner"))
            {
                foreach (DataGridViewRow row in dgvMatches.Rows)
                {
                    object winnerValue = row.Cells["Winner"].Value;
                    string winner = winnerValue != null ? winnerValue.ToString() : "TBD";
                    if (winner != "TBD")
                    {
                        row.Cells["Winner"].Style.ForeColor = Color.Green;
                        row.Cells["Winner"].Style.Font = new Font("Arial", 9, FontStyle.Bold);
                    }
                    else
                    {
                        row.Cells["Winner"].Style.ForeColor = Color.Red;
                        row.Cells["Winner"].Style.Font = new Font("Arial", 9, FontStyle.Italic);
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

        private void ClearMatchForm()
        {
            if (cmbMatchTournament.Items.Count > 0) cmbMatchTournament.SelectedIndex = 0;
            if (cmbMatchTeam1.Items.Count > 0) cmbMatchTeam1.SelectedIndex = 0;
            if (cmbMatchTeam2.Items.Count > 1) cmbMatchTeam2.SelectedIndex = 1;
            dtpMatchDate.Value = DateTime.Now;
            selectedMatchId = 0;
            lblMatchSelectedId.Text = "Selected ID: None";
            btnMatchUpdate.Enabled = false;
            btnMatchDelete.Enabled = false;
            btnMatchSave.Text = "SAVE";

            UpdateWinnerComboItems();
        }

        private void dtpMatchDate_ValueChanged(object sender, EventArgs e)
        {

        }

        private void dgvMatches_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                DataGridViewRow row = dgvMatches.Rows[e.RowIndex];
                selectedMatchId = Convert.ToInt32(row.Cells["ID"].Value);
                cmbMatchTournament.Text = row.Cells["Tournament"].Value.ToString();
                cmbMatchTeam1.Text = row.Cells["Team 1"].Value.ToString();
                cmbMatchTeam2.Text = row.Cells["Team 2"].Value.ToString();
                dtpMatchDate.Value = Convert.ToDateTime(row.Cells["Match Date"].Value);

                UpdateWinnerComboItems();

                string winner = row.Cells["Winner"].Value.ToString();
                if (winner != "TBD" && cmbMatchWinner.Items.Contains(winner))
                    cmbMatchWinner.Text = winner;
                else
                    cmbMatchWinner.SelectedIndex = 0;

                lblMatchSelectedId.Text = $"Selected ID: {selectedMatchId}";
                btnMatchUpdate.Enabled = true;
                btnMatchDelete.Enabled = true;
                btnMatchSave.Text = "UPDATE";
            }
        }

        private void cmbMatchTeam1_SelectionChangeCommitted(object sender, EventArgs e)
        {
            if (cmbMatchTeam1.SelectedValue != null && cmbMatchTeam2.SelectedValue != null &&
        cmbMatchTeam1.SelectedValue == cmbMatchTeam2.SelectedValue)
            {
                MessageBox.Show("Team 1 and Team 2 cannot be the same. Please choose a different team.", "Invalid Selection",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                // Revert Team2 to the first item that is not equal to Team1
                foreach (var item in cmbMatchTeam2.Items)
                {
                    if (cmbMatchTeam2.GetItemText(item) != cmbMatchTeam1.Text)
                    {
                        cmbMatchTeam2.SelectedItem = item;
                        break;
                    }
                }
            }
            UpdateWinnerComboItems();
        }

        private void cmbMatchTeam2_SelectionChangeCommitted(object sender, EventArgs e)
        {
            if (cmbMatchTeam1.SelectedValue != null && cmbMatchTeam2.SelectedValue != null &&
        cmbMatchTeam1.SelectedValue == cmbMatchTeam2.SelectedValue)
            {
                MessageBox.Show("Team 1 and Team 2 cannot be the same. Please choose a different team.", "Invalid Selection",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                foreach (var item in cmbMatchTeam1.Items)
                {
                    if (cmbMatchTeam1.GetItemText(item) != cmbMatchTeam2.Text)
                    {
                        cmbMatchTeam1.SelectedItem = item;
                        break;
                    }
                }
            }
            UpdateWinnerComboItems();
        }


        // new Match tab components and methods
        private void cmbMatchTournament_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void cmbMatchWinner_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void btnMatchSave_Click(object sender, EventArgs e)
        {
            // ---- Tournament must be selected (DropDownList guarantees a valid ID) ----
            if (cmbMatchTournament.SelectedValue == null)
            {
                MessageBox.Show("Please select a tournament.", "Validation Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            object tournamentId = cmbMatchTournament.SelectedValue;

            // ---- Teams validation ----
            if (cmbMatchTeam1.SelectedValue == null || cmbMatchTeam2.SelectedValue == null)
            {
                MessageBox.Show("Please select both teams.", "Validation Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (cmbMatchTeam1.SelectedValue == cmbMatchTeam2.SelectedValue)
            {
                MessageBox.Show("Team 1 and Team 2 cannot be the same!", "Validation Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (selectedMatchId == 0) // ADD new match (winner = NULL)
            {
                string query = @"INSERT INTO matches (tournament_id, program1_id, program2_id, match_date)
                         VALUES (@tour, @t1, @t2, @date)";
                MySqlParameter[] param = {
                    new MySqlParameter("@tour", tournamentId),
                    new MySqlParameter("@t1", cmbMatchTeam1.SelectedValue),
                    new MySqlParameter("@t2", cmbMatchTeam2.SelectedValue),
                    new MySqlParameter("@date", dtpMatchDate.Value)
                };
                db.ExecuteNonQuery(query, param);
                MessageBox.Show("Match scheduled successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else // UPDATE – record winner (only winner is required, but we allow other changes as well)
            {
                string selectedWinner = cmbMatchWinner.SelectedItem?.ToString();
                object winnerId = DBNull.Value;
                if (selectedWinner != null && selectedWinner != "TBD")
                {
                    DataTable programs = db.ExecuteQuery("SELECT program_id FROM programs WHERE program_code = @code",
                        new MySqlParameter[] { new MySqlParameter("@code", selectedWinner) });
                    if (programs.Rows.Count > 0)
                        winnerId = programs.Rows[0]["program_id"];
                }

                string query = @"UPDATE matches SET
                         tournament_id = @tour,
                         program1_id = @t1,
                         program2_id = @t2,
                         match_date = @date,
                         winning_program_id = @winner
                         WHERE match_id = @id";
                MySqlParameter[] param = {
                    new MySqlParameter("@tour", tournamentId),
                    new MySqlParameter("@t1", cmbMatchTeam1.SelectedValue),
                    new MySqlParameter("@t2", cmbMatchTeam2.SelectedValue),
                    new MySqlParameter("@date", dtpMatchDate.Value),
                    new MySqlParameter("@winner", winnerId),
                    new MySqlParameter("@id", selectedMatchId)
                };
                db.ExecuteNonQuery(query, param);
                MessageBox.Show("Match updated successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            ClearMatchForm();
            LoadMatches();
            LoadStatsCards();
        }

        private void btnMatchAdd_Click(object sender, EventArgs e)
        {
            ClearMatchForm();
            cmbMatchTournament.Focus();
            btnMatchSave.Text = "SAVE";
        }

        private void btnMatchUpdate_Click(object sender, EventArgs e)
        {
            if (selectedMatchId == 0)
            {
                MessageBox.Show("Please select a match from the list first.", "No Selection",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            btnMatchSave.Text = "UPDATE";
        }

        private void btnMatchDelete_Click(object sender, EventArgs e)
        {
            if (selectedMatchId == 0)
            {
                MessageBox.Show("Please select a match to delete.", "No Selection",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            DialogResult confirm = MessageBox.Show("Delete this match?", "Confirm Delete",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (confirm == DialogResult.Yes)
            {
                db.ExecuteNonQuery("DELETE FROM matches WHERE match_id = @id",
                    new MySqlParameter[] { new MySqlParameter("@id", selectedMatchId) });
                MessageBox.Show("Match deleted!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ClearMatchForm();
                LoadMatches();
                LoadStatsCards();
            }
        }

        private void txtMatchSearch_TextChanged(object sender, EventArgs e)
        {
            LoadMatches(txtMatchSearch.Text);
        }

        private void btnMatchSearch_Click(object sender, EventArgs e)
        {
            LoadMatches(txtMatchSearch.Text);
        }

        private void btnMatchClear_Click(object sender, EventArgs e)
        {
            ClearMatchForm();
        }

        private void btnMatchRefresh_Click(object sender, EventArgs e)
        {
            txtMatchSearch.Clear();
            LoadMatches();
            ClearMatchForm();
        }

        private void UpdateWinnerComboItems()
        {
            cmbMatchWinner.Items.Clear();
            cmbMatchWinner.Items.Add("TBD");
            if (cmbMatchTeam1.SelectedValue != null && cmbMatchTeam2.SelectedValue != null)
            {
                string team1 = cmbMatchTeam1.Text;
                string team2 = cmbMatchTeam2.Text;
                if (!string.IsNullOrEmpty(team1)) cmbMatchWinner.Items.Add(team1);
                if (!string.IsNullOrEmpty(team2)) cmbMatchWinner.Items.Add(team2);
            }
            if (cmbMatchWinner.Items.Count > 0) cmbMatchWinner.SelectedIndex = 0;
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

        private void btnDashboard_Click(object sender, EventArgs e)
        {

        }

    }
}
