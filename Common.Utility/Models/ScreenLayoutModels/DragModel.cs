namespace Common.Utility.Models.ScreenLayoutModels
{
    public class DragModel: IEquatable<DragModel>
    {
        public string Row { get; set; }
        public List<Column> Columns { get; set; } = new();

        public bool Equals(DragModel? other)
        {
            if (other is null) return false;
            var isEqual = Row == other.Row &&
                          Columns.SequenceEqual(other.Columns);
            return isEqual;
        }

        public override string ToString()
        {
            return $"{Row}{Columns.Count}";
        }
    }
    public class Column: IEquatable<Column>
    {
        public int column { get; set; }
        public string RowSpan { get; set; }
        public string ColSpan { get; set; }
        public ScreenLayoutDetailsModel? CellLayoutDetails { get; set; } = null;
        public double Height { get; set; }
        public double Width { get; set; }
        
        public bool Equals(Column? other)
        {
            if (other is null) return false;
            var isEqual = column == other.column &&
                RowSpan == other.RowSpan &&
                ColSpan == other.ColSpan &&
                Height.Equals(other.Height) &&
                Width.Equals(other.Width) &&
                CellLayoutDetails == null && other.CellLayoutDetails == null || CellLayoutDetails?.Equals(other.CellLayoutDetails) == true;
            return isEqual;
        }

        public override string ToString()
        {
            return $"{column}RowSpan=>{RowSpan}ColSpan=>{ColSpan}";
        }
    }
}
