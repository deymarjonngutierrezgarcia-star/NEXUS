namespace NEXUS.WinForms
{
    partial class FormJuego
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            rtbLog = new RichTextBox();
            btnExplorar = new Button();
            btnGuardar = new Button();
            btnVolver = new Button();
            SuspendLayout();
            // 
            // rtbLog
            // 
            rtbLog.Location = new Point(52, 12);
            rtbLog.Name = "rtbLog";
            rtbLog.Size = new Size(656, 203);
            rtbLog.TabIndex = 1;
            rtbLog.Text = "";
            // 
            // btnExplorar
            // 
            btnExplorar.Location = new Point(372, 242);
            btnExplorar.Name = "btnExplorar";
            btnExplorar.Size = new Size(112, 34);
            btnExplorar.TabIndex = 2;
            btnExplorar.Text = "EXPLORAR ";
            btnExplorar.UseVisualStyleBackColor = true;
            btnExplorar.Click += btnExplorar_Click;
            // 
            // btnGuardar
            // 
            btnGuardar.Location = new Point(354, 282);
            btnGuardar.Name = "btnGuardar";
            btnGuardar.Size = new Size(150, 34);
            btnGuardar.TabIndex = 3;
            btnGuardar.Text = "Guardar Partida ";
            btnGuardar.UseVisualStyleBackColor = true;
            btnGuardar.Click += btnGuardar_Click;
            // 
            // btnVolver
            // 
            btnVolver.Location = new Point(334, 322);
            btnVolver.Name = "btnVolver";
            btnVolver.Size = new Size(211, 34);
            btnVolver.TabIndex = 4;
            btnVolver.Text = "Volver al menu";
            btnVolver.UseVisualStyleBackColor = true;
            btnVolver.Click += btnVolver_Click;
            // 
            // FormJuego
            // 
            AutoScaleDimensions = new SizeF(10F, 25F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(800, 450);
            Controls.Add(btnVolver);
            Controls.Add(btnGuardar);
            Controls.Add(btnExplorar);
            Controls.Add(rtbLog);
            Name = "FormJuego";
            Text = "FormJuego";
            ResumeLayout(false);
        }

        #endregion

        private RichTextBox rtbLog;
        private Button btnExplorar;
        private Button btnGuardar;
        private Button btnVolver;
    }
}