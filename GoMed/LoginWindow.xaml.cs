using System;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using GoMed.Data;
using GoMed.Models;
using GoMed.Properties;
using GoMed.Utils;

namespace GoMed
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
            CargarEmailGuardado();
            ActualizarIconoTema();
        }

        private void Ventana_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                DragMove();
            }
        }

        private void BtnCerrar_MouseDown(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            this.Close();
        }

        private void BtnTema_MouseDown(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            App.AlternarTema();
            ActualizarIconoTema();
        }

        private void ActualizarIconoTema()
        {
            iconSol.Visibility = App.EsModoOscuro ? Visibility.Visible : Visibility.Collapsed;
            iconLuna.Visibility = App.EsModoOscuro ? Visibility.Collapsed : Visibility.Visible;
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            string email = txtEmail.Text;
            string password = txtPassword.Password;

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Por favor, ingrese email y contraseña.", "Campos Vacíos", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (var context = new GoMed.Data.AppContext())
                {
                    Medico medico = context.Medicos.FirstOrDefault(u => u.NombreUsuario.ToLower() == email.ToLower());

                    if (medico == null)
                    {
                        MessageBox.Show("Email o contraseña incorrectos.", "Error de Acceso", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    bool esPasswordValido = BCrypt.Net.BCrypt.Verify(password, medico.PasswordHash);

                    if (esPasswordValido)
                    {
                        SesionUsuario.MedicoID = medico.MedicoID;
                        SesionUsuario.NombreCompleto = $"{medico.Nombre} {medico.Apellido}";

                        if (chkRecordarEmail.IsChecked == true)
                        {
                            Settings.Default.EmailGuardado = txtEmail.Text;
                        }
                        else
                        {
                            Settings.Default.EmailGuardado = "";
                        }
                        Settings.Default.Save();

                        MessageBox.Show($"¡Bienvenido Dr. {medico.Apellido}!", "Acceso Exitoso", MessageBoxButton.OK, MessageBoxImage.Information);

                        MainWindow mainWindow = new MainWindow();
                        mainWindow.Show();

                        this.Close();
                    }
                    else
                    {
                        MessageBox.Show("Email o contraseña incorrectos.", "Error de Acceso", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ocurrió un error inesperado: {ex.Message}", "Error de Base de Datos", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnMostrarRegistro_Click(object sender, RoutedEventArgs e)
        {
            RegistroWindow registroWin = new RegistroWindow();
            registroWin.ShowDialog();
        }

        private void CargarEmailGuardado()
        {
            if (!string.IsNullOrEmpty(Settings.Default.EmailGuardado))
            {
                txtEmail.Text = Settings.Default.EmailGuardado;
                chkRecordarEmail.IsChecked = true;
            }
        }
    }
}