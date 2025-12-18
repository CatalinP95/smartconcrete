import { Component, inject } from '@angular/core';
import { AuthService, LocalizationPipe } from '@abp/ng.core';
import * as am5 from "@amcharts/amcharts5";
import am5themes_Animated from "@amcharts/amcharts5/themes/Animated";
import * as am5percent from "@amcharts/amcharts5/percent";
import { OrdersService } from '../proxy/orders';
import { forkJoin } from 'rxjs';


@Component({
  selector: 'app-home',
  templateUrl: './home.component.html',
  styleUrls: ['./home.component.scss'],
})
export class HomeComponent {
  private authService = inject(AuthService);
  private ordersService = inject(OrdersService);

  lastWeekData: any;
  newWeekData: any;

  get hasLoggedIn(): boolean {
    return this.authService.isAuthenticated
  }

  login() {
    this.authService.navigateToLogin();
  }


  ngOnInit(): void {

    forkJoin({
      lastWeek: this.ordersService.getConsumtionLastWeek(),
      nextWeek: this.ordersService.getPredictionForNextWeek()
    }).subscribe(result => {
      this.lastWeekData = result.lastWeek;
      this.newWeekData = result.nextWeek.predictionByItem;

      console.log('Last Week Data:', this.lastWeekData);
      console.log('Next Week Data:', this.newWeekData);
      // continue here after BOTH finished


      this.rendingChart(this.lastWeekData, this.newWeekData);


    });
  }

  rendingChart(lastWeekData, newWeekData) {
    var root = am5.Root.new("chartdiv");

    // // Set themes
    // // https://www.amcharts.com/docs/v5/concepts/themes/
    root.setThemes([
      am5themes_Animated.new(root)
    ]);

    root.container.set("layout", root.verticalLayout);

    // Create container to hold charts
    var chartContainer = root.container.children.push(am5.Container.new(root, {
      layout: root.horizontalLayout,
      width: am5.p100,
      height: am5.p100
    }));
    var chart = chartContainer.children.push(
      am5percent.PieChart.new(root, {
        endAngle: 270,
        innerRadius: am5.percent(60)
      })
    );


    var series = chart.series.push(
      am5percent.PieSeries.new(root, {
        valueField: "predictedConsumption",
        categoryField: "productName",
        endAngle: 270,
        alignLabels: false
      })
    );

    series.children.push(am5.Label.new(root, {
      centerX: am5.percent(50),
      centerY: am5.percent(50),
      text: "Last week: {valueSum}",
      populateText: true,
      fontSize: "1.5em"
    }));

    series.slices.template.setAll({
      cornerRadius: 8
    })

    series.states.create("hidden", {
      endAngle: -90
    });

    series.labels.template.setAll({
      textType: "circular"
    });


    // // Create the 2nd chart
    // // https://www.amcharts.com/docs/v5/charts/percent-charts/pie-chart/
    var chart2 = chartContainer.children.push(
      am5percent.PieChart.new(root, {
        endAngle: 270,
        innerRadius: am5.percent(60)
      })
    );

    var series2 = chart2.series.push(
      am5percent.PieSeries.new(root, {
        valueField: "predictedConsumption",
        categoryField: "productName",
        endAngle: 270,
        alignLabels: false,
        tooltip: am5.Tooltip.new(root, {}) // a separate tooltip needed for this series
      })
    );

    series2.children.push(am5.Label.new(root, {
      centerX: am5.percent(50),
      centerY: am5.percent(50),
      text: "Prediction for next \n week: {valueSum}",
      populateText: true,
      fontSize: "1.5em"
    }));

    series2.slices.template.setAll({
      cornerRadius: 8
    })

    series2.states.create("hidden", {
      endAngle: -90
    });

    series2.labels.template.setAll({
      textType: "circular"
    });


    // Duplicate interaction
    // Must be added before setting data
    series.slices.template.events.on("pointerover", function (ev) {
      var slice = ev.target;
      var dataItem = slice.dataItem;
      var otherSlice = getSlice(dataItem, series2);

      if (otherSlice) {
        otherSlice.hover();
      }
    });

    series.slices.template.events.on("pointerout", function (ev) {
      var slice = ev.target;
      var dataItem = slice.dataItem;
      var otherSlice = getSlice(dataItem, series2);

      if (otherSlice) {
        otherSlice.unhover();
      }
    });

    series.slices.template.on("active", function (active, target) {
      var slice = target;
      var dataItem = slice.dataItem;
      var otherSlice = getSlice(dataItem, series2);

      if (otherSlice) {
        otherSlice.set("active", active);
      }
    });

    // Same for the 2nd series
    series2.slices.template.events.on("pointerover", function (ev) {
      var slice = ev.target;
      var dataItem = slice.dataItem;
      var otherSlice = getSlice(dataItem, series);

      if (otherSlice) {
        otherSlice.hover();
      }
    });

    series2.slices.template.events.on("pointerout", function (ev) {
      var slice = ev.target;
      var dataItem = slice.dataItem;
      var otherSlice = getSlice(dataItem, series);

      if (otherSlice) {
        otherSlice.unhover();
      }
    });

    series2.slices.template.on("active", function (active, target) {
      var slice = target;
      var dataItem = slice.dataItem;
      var otherSlice = getSlice(dataItem, series);

      if (otherSlice) {
        otherSlice.set("active", active);
      }
    });
    series.labels.template.set("forceHidden", true);
    series2.labels.template.set("forceHidden", true);

    // Set data
    // https://www.amcharts.com/docs/v5/charts/percent-charts/pie-chart/#Setting_data
    series.data.setAll(this.lastWeekData);

    // Set data
    // https://www.amcharts.com/docs/v5/charts/percent-charts/pie-chart/#Setting_data
    series2.data.setAll(this.newWeekData);





    // Create legend
    var legend = root.container.children.push(am5.Legend.new(root, {
      x: am5.percent(50),
      centerX: am5.percent(50)
    }));


    // Trigger all the same for the 2nd series
    legend.itemContainers.template.events.on("pointerover", function (ev) {
      var dataItem = ev.target.dataItem.dataContext;
      var slice = getSlice(dataItem, series2);
      slice.hover();
    });

    legend.itemContainers.template.events.on("pointerout", function (ev) {
      var dataItem = ev.target.dataItem.dataContext;
      var slice = getSlice(dataItem, series2);
      slice.unhover();
    });

    legend.itemContainers.template.on("disabled", function (disabled, target) {
      var dataItem = target.dataItem.dataContext;
      var slice = this.getSlice(dataItem, series2);
      if (disabled) {
        series2.hideDataItem(slice.dataItem);
      }
      else {
        series2.showDataItem(slice.dataItem);
      }
    });

    legend.data.setAll(series.dataItems);

    series.appear(1000, 100);
  }
}

function getSlice(dataItem, series): any {
  var otherSlice: any = null;
  am5.array.each(series.dataItems, function (di: any) {
    if (di.get("category") === dataItem.get("category")) {
      otherSlice = di.get("slice");
    }
  });

  return otherSlice;
}

