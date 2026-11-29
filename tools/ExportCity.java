import java.awt.*;
import java.awt.image.*;
import java.io.*;
import java.util.*;
import javax.imageio.ImageIO;
import com.badlogic.gdx.files.FileHandle;
import com.badlogic.gdx.graphics.g2d.TextureAtlas;

// Reassemble locally installed STS1 City atlas layers at their original trim offsets.
public class ExportCity {
 static final int W=1920,H=1080;
 static final Map<String,BufferedImage> pages=new HashMap<>();
 static final Map<String,TextureAtlas.TextureAtlasData.Region> regions=new HashMap<>();
 static void draw(BufferedImage target,String name,float opacity)throws Exception {
  var r=regions.get("mod/"+name);if(r==null)throw new IOException("Missing City atlas region: "+name);
  if(r.rotate)throw new IOException("Unexpected rotated City atlas region: "+name);
  var page=pages.get(r.page.textureFile.path());
  if(page==null){page=ImageIO.read(r.page.textureFile.file());pages.put(r.page.textureFile.path(),page);}
  Graphics2D g=target.createGraphics();g.setComposite(AlphaComposite.SrcOver.derive(opacity));
  int x=Math.round(r.offsetX),y=H-Math.round(r.offsetY)-r.height;
  g.drawImage(page,x,y,x+r.width,y+r.height,r.left,r.top,r.left+r.width,r.top+r.height,null);g.dispose();
 }
 static BufferedImage canvas(){return new BufferedImage(W,H,BufferedImage.TYPE_INT_ARGB);}
 public static void main(String[] args)throws Exception {
  var root=new File(args[0]);var out=new File(args[1]);out.mkdirs();
  var atlas=new TextureAtlas.TextureAtlasData(new FileHandle(new File(root,"scene.atlas")),new FileHandle(root),false);
  for(var r:atlas.getRegions())regions.put(r.name,r);
  for(String style:new String[]{"city","collector"}){
   var bg=canvas();Graphics2D g=bg.createGraphics();g.setColor(new Color(15,18,25));g.fillRect(0,0,W,H);g.dispose();
   for(String region:new String[]{"bg1","floor","ceiling","mg1"})draw(bg,region,1);
   if(style.equals("collector"))draw(bg,"throne",1);
   // The original front layer is kept behind actors in STS2 to avoid obscuring targets.
   draw(bg,"fg",1);
   ImageIO.write(bg,"png",new File(out,style+".png"));
   var glow=canvas();draw(glow,"bgGlowv2",0.7f);draw(glow,"mg1Glow",0.7f);draw(glow,"fgGlow",0.7f);
   if(style.equals("collector"))draw(glow,"throneGlow",0.85f);
   ImageIO.write(glow,"png",new File(out,style+"-glow.png"));
   System.out.println("Exported "+style+" arena at "+W+"x"+H);
  }
 }
}
