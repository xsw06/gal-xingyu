using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Globalization;

public class LayoutExtentConverter : IValueConverter {
 public double Limit {get;set;}
 public object Convert(object value,Type type,object parameter,CultureInfo culture){return Math.Max(0,Math.Min(Limit,System.Convert.ToDouble(value)-30));}
 public object ConvertBack(object value,Type type,object parameter,CultureInfo culture){return Binding.DoNothing;}
}

public partial class GlassWindow {
 void OpenGameProfile(Game game){
  if(game==null)return;
  appearanceEditing=false;
  var host=OpenOverlay(game.Title,820,700);
  var title=Glass.Text("游戏介绍",20,null,true);
  title.Margin=new Thickness(0,0,0,16);host.Children.Add(title);
  var text=Glass.Text(String.IsNullOrWhiteSpace(game.Description)?"可以在“游戏设置”里填写你自己的游戏介绍。":game.Description,14,Glass.Muted);
  text.LineHeight=26;host.Children.Add(text);
 }
}
