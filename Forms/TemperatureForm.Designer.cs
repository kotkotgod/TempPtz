namespace WeatherForecast.Forms;

partial class TemperatureForm
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    private void InitializeComponent()
    {
        lblStart = new Label();
        lblEnd = new Label();
        dtpStart = new DateTimePicker();
        dtpEnd = new DateTimePicker();
        btnShow = new Button();
        btnCancel = new Button();
        dgvForecast = new DataGridView();
        colDate = new DataGridViewTextBoxColumn();
        colNight = new DataGridViewTextBoxColumn();
        colMorning = new DataGridViewTextBoxColumn();
        colDay = new DataGridViewTextBoxColumn();
        colEvening = new DataGridViewTextBoxColumn();
        ((System.ComponentModel.ISupportInitialize)dgvForecast).BeginInit();
        SuspendLayout();

        lblStart.AutoSize = true;
        lblStart.Location = new Point(12, 16);
        lblStart.Name = "lblStart";
        lblStart.Size = new Size(28, 15);
        lblStart.Text = "С:";

        dtpStart.Format = DateTimePickerFormat.Short;
        dtpStart.Location = new Point(46, 12);
        dtpStart.Name = "dtpStart";
        dtpStart.Size = new Size(120, 23);
        dtpStart.ValueChanged += DtpStart_ValueChanged;

        lblEnd.AutoSize = true;
        lblEnd.Location = new Point(182, 16);
        lblEnd.Name = "lblEnd";
        lblEnd.Size = new Size(28, 15);
        lblEnd.Text = "По:";

        dtpEnd.Format = DateTimePickerFormat.Short;
        dtpEnd.Location = new Point(216, 12);
        dtpEnd.Name = "dtpEnd";
        dtpEnd.Size = new Size(120, 23);
        dtpEnd.ValueChanged += DtpEnd_ValueChanged;

        btnShow.Location = new Point(352, 11);
        btnShow.Name = "btnShow";
        btnShow.Size = new Size(90, 25);
        btnShow.Text = "Показать";
        btnShow.UseVisualStyleBackColor = true;
        btnShow.Click += BtnShow_Click;

        btnCancel.Location = new Point(448, 11);
        btnCancel.Name = "btnCancel";
        btnCancel.Size = new Size(90, 25);
        btnCancel.Text = "Отмена";
        btnCancel.UseVisualStyleBackColor = true;
        btnCancel.Enabled = false;
        btnCancel.Click += BtnCancel_Click;

        dgvForecast.AllowUserToAddRows = false;
        dgvForecast.AllowUserToDeleteRows = false;
        dgvForecast.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        dgvForecast.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        dgvForecast.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        dgvForecast.Columns.AddRange(new DataGridViewColumn[] { colDate, colNight, colMorning, colDay, colEvening });
        dgvForecast.Location = new Point(12, 48);
        dgvForecast.Name = "dgvForecast";
        dgvForecast.ReadOnly = true;
        dgvForecast.RowHeadersVisible = false;
        dgvForecast.Size = new Size(596, 340);
        dgvForecast.TabIndex = 5;

        colDate.HeaderText = "Дата";
        colDate.Name = "colDate";
        colNight.HeaderText = "Ночь";
        colNight.Name = "colNight";
        colMorning.HeaderText = "Утро";
        colMorning.Name = "colMorning";
        colDay.HeaderText = "День";
        colDay.Name = "colDay";
        colEvening.HeaderText = "Вечер";
        colEvening.Name = "colEvening";

        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(620, 400);
        Controls.Add(dgvForecast);
        Controls.Add(btnCancel);
        Controls.Add(btnShow);
        Controls.Add(dtpEnd);
        Controls.Add(lblEnd);
        Controls.Add(dtpStart);
        Controls.Add(lblStart);
        MinimumSize = new Size(520, 320);
        Name = "TemperatureForm";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Прогноз погоды в Петрозаводске";
        ((System.ComponentModel.ISupportInitialize)dgvForecast).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }

    #endregion

    private Label lblStart;
    private Label lblEnd;
    private DateTimePicker dtpStart;
    private DateTimePicker dtpEnd;
    private Button btnShow;
    private Button btnCancel;
    private DataGridView dgvForecast;
    private DataGridViewTextBoxColumn colDate;
    private DataGridViewTextBoxColumn colNight;
    private DataGridViewTextBoxColumn colMorning;
    private DataGridViewTextBoxColumn colDay;
    private DataGridViewTextBoxColumn colEvening;
}
