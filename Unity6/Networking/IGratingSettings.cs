
namespace QuantumScatter
{

    public interface IGratingSettingsClient
    {
        public void UpdateGratingSettings(int slits, int rows, float slitWide, float slitHigh, float slitInterval, float rowInterval);
    }
    public interface IGratingSettings 
    {
        public int RowCount
        {
            get;
            set;
        }
        public int SlitCount
        {
            get;
            set;
        }
        public float SlitHeightFrac
        {
            get;
            set;
        }
        public float SlitWidthFrac
        {
            get;
            set;
        }

        public float SlitHeight
        {
            get;
            set;
        }
        public float SlitWidth
        {
            get;
            set;
        }

        public float SlitPitch
        {
            get;
            set;
        }

        public float RowPitch
        {
            get;
            set;
        }
    }
}
