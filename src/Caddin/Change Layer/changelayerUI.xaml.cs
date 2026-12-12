using System.Windows;

namespace ChangeLayerAddin
{
    public partial class ChangeLayerUI : Window
    {
        // Biến lưu trữ tên Layer được chọn để truyền ra ngoài
        public string SelectedLayerName { get; private set; }
        
        // Biến kiểm tra xem người dùng có bấm nút Xác nhận hay không
        public bool IsConfirmed { get; private set; }

        public ChangeLayerUI()
        {
            // Tải giao diện XAML vào class
            System.Windows.Application.LoadComponent(this, new System.Uri("/ChangeLayerAddin;component/ChangeLayerUI.xaml", System.UriKind.Relative));
            
            // Gán sự kiện cho nút bấm
            btnApply.Click += BtnApply_Click;
        }

        private void BtnApply_Click(object sender, RoutedEventArgs e)
        {
            // Kiểm tra xem người dùng đã chọn layer nào trong ComboBox chưa
            if (cmbLayers.SelectedItem != null)
            {
                SelectedLayerName = cmbLayers.SelectedItem.ToString();
                IsConfirmed = true;
                
                // Đóng cửa sổ sau khi xác nhận
                this.DialogResult = true; 
                this.Close();
            }
            else
            {
                MessageBox.Show("Vui lòng chọn một Layer từ danh sách!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}