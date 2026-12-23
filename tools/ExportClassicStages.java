import java.awt.*;
import java.awt.image.*;
import java.io.*;
import java.util.*;
import javax.imageio.ImageIO;
import com.badlogic.gdx.files.FileHandle;
import com.badlogic.gdx.graphics.g2d.TextureAtlas;

// Rebuilds the STS1 act combat stage from its original atlas pages and trim offsets.
public class ExportClassicStages {
    static final int W=1920,H=1136;
    static final Map<String,BufferedImage> pages=new HashMap<>();
    static final Map<String,TextureAtlas.TextureAtlasData.Region> regions=new HashMap<>();

    static void draw(BufferedImage target,String name) throws Exception {
        var r=regions.get(name);
        if(r==null)throw new IOException("Missing stage region: "+name);
        if(r.rotate)throw new IOException("Rotated stage region: "+name);
        var page=pages.get(r.page.textureFile.path());
        if(page==null){page=ImageIO.read(r.page.textureFile.file());pages.put(r.page.textureFile.path(),page);}
        int x=Math.round(r.offsetX),y=H-Math.round(r.offsetY)-r.height;
        Graphics2D g=target.createGraphics();
        g.setRenderingHint(RenderingHints.KEY_INTERPOLATION,RenderingHints.VALUE_INTERPOLATION_BILINEAR);
        g.drawImage(page,x,y,x+r.width,y+r.height,r.left,r.top,r.left+r.width,r.top+r.height,null);
        g.dispose();
    }

    public static void main(String[] args) throws Exception {
        File source=new File(args[0]),out=new File(args[1]);out.mkdirs();
        String stage=args[2];
        var atlas=new TextureAtlas.TextureAtlasData(new FileHandle(new File(source,"scene.atlas")),new FileHandle(source),false);
        for(var region:atlas.getRegions())regions.put(region.name,region);
        BufferedImage result=new BufferedImage(W,H,BufferedImage.TYPE_INT_ARGB);
        if(stage.equals("bottom")){
            for(String name:new String[]{"bg","mod/mg","mod/ceiling","mod/fg"})draw(result,name);
        }else if(stage.equals("beyond")){
            for(String name:new String[]{"bg","mod/bg1","mod/bg2","mod/floor","mod/ceiling","mod/fg"})draw(result,name);
        }else throw new IllegalArgumentException("Unknown stage: "+stage);
        ImageIO.write(result,"png",new File(out,stage+".png"));
        System.out.println("Exported "+stage+" stage at "+W+"x"+H);
    }
}
